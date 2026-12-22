using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Editor.Tools
{
    /// <summary>수동 원격 배포용 에디터 창: Prod 프로필 콘텐츠 빌드 + tools/upload-addressables.sh 업로드.</summary>
    public sealed class AddressablesUploadWindow : EditorWindow
    {
        private const string ProfileName = "Prod";
        private const string PrefKeyPrefix = "Solitaire.R2.";
        private const string SecretSessionKey = "Solitaire.R2.SecretAccessKey";
        private const int UploadTimeoutMs = 600_000;

        private enum PendingAction { None, Build, Upload, BuildAndUpload }

        private PendingAction pending;
        private string accountId;
        private string accessKeyId;
        private string secretAccessKey;
        private string lastRunSummary = "대기 중.";

        [MenuItem("Solitaire/Addressables/Remote Upload")]
        private static void Open()
        {
            var window = GetWindow<AddressablesUploadWindow>("Remote Upload");
            window.minSize = new Vector2(440f, 260f);
        }

        private void OnEnable()
        {
            accountId = EditorPrefs.GetString(PrefKeyPrefix + "AccountId", "");
            accessKeyId = EditorPrefs.GetString(PrefKeyPrefix + "AccessKeyId", "");
            // Secret은 평문 영속 저장을 피한다: SessionState는 도메인 리로드는 버티고
            // 에디터 종료 시 사라진다. 장기 사용은 환경변수 R2_SECRET_ACCESS_KEY 권장.
            secretAccessKey = SessionState.GetString(SecretSessionKey, "");
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Account/Access Key는 EditorPrefs(이 머신, 평문)에, Secret은 에디터 세션에만 저장됩니다. "
                + "비워두면 환경변수 R2_ACCOUNT_ID / R2_ACCESS_KEY_ID / R2_SECRET_ACCESS_KEY를 사용합니다. "
                + "CI는 GitHub Secrets를 씁니다.", MessageType.Info);

            EditorGUI.BeginChangeCheck();
            accountId = EditorGUILayout.TextField("Account ID", accountId);
            accessKeyId = EditorGUILayout.TextField("Access Key ID", accessKeyId);
            secretAccessKey = EditorGUILayout.PasswordField("Secret Access Key", secretAccessKey);
            if (EditorGUI.EndChangeCheck())
            {
                EditorPrefs.SetString(PrefKeyPrefix + "AccountId", accountId);
                EditorPrefs.SetString(PrefKeyPrefix + "AccessKeyId", accessKeyId);
                SessionState.SetString(SecretSessionKey, secretAccessKey);
            }

            EditorGUILayout.Space();
            var target = EditorUserBuildSettings.activeBuildTarget.ToString();
            EditorGUILayout.LabelField("대상 플랫폼", target);
            // 목적지 버킷/프리픽스는 스크립트가 단일 정본으로 결정한다 — 여기 중복 표기하지 않는다.
            EditorGUILayout.LabelField("업로드 원본", $"ServerData/{target}/");

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(pending != PendingAction.None))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button($"Build Content ({ProfileName})")) Schedule(PendingAction.Build);
                if (GUILayout.Button("Upload")) Schedule(PendingAction.Upload);
                if (GUILayout.Button("Build + Upload")) Schedule(PendingAction.BuildAndUpload);
            }

            EditorGUILayout.HelpBox(lastRunSummary, MessageType.None);
        }

        // GUI 이벤트 안에서 장시간 작업/다이얼로그를 돌리면 IMGUI 레이아웃이 깨진다 — delayCall로 이월.
        private void Schedule(PendingAction action)
        {
            pending = action;
            EditorApplication.delayCall += RunPending;
        }

        private void RunPending()
        {
            var action = pending;
            pending = PendingAction.None;
            try
            {
                var target = EditorUserBuildSettings.activeBuildTarget.ToString();
                switch (action)
                {
                    case PendingAction.Build:
                        RunBuild(target);
                        break;
                    case PendingAction.Upload:
                        RunUpload(target);
                        break;
                    case PendingAction.BuildAndUpload:
                        if (RunBuild(target)) RunUpload(target);
                        break;
                }
            }
            finally
            {
                Repaint();
            }
        }

        private bool RunBuild(string target)
        {
            var previousProfileId = CIBuilder.ApplyAddressablesProfile(ProfileName);
            try
            {
                AddressableAssetSettings.BuildPlayerContent(out var result);
                var error = result?.Error;
                if (!string.IsNullOrEmpty(error))
                {
                    lastRunSummary = $"콘텐츠 빌드 실패: {error}";
                    Debug.LogError($"[RemoteUpload] {lastRunSummary}");
                    return false;
                }
                // 정식 릴리스라면 이 파일이 Release 자산과 짝이 맞아야 콘텐츠 업데이트가 가능하다 (docs §3.2).
                lastRunSummary = "콘텐츠 빌드 성공. ServerData/ 갱신됨.\n"
                    + $"content_state: Assets/AddressableAssetsData/{target}/addressables_content_state.bin";
                return true;
            }
            finally
            {
                CIBuilder.RestoreAddressablesProfile(previousProfileId);
            }
        }

        private void RunUpload(string target)
        {
            // 배포 플랫폼 수동 업로드는 release.yml/Content Update의 가드(태그·버전·베이스라인)를
            // 전부 우회한다 — 라이브 카탈로그를 덮어쓸 수 있으므로 명시적 확인을 요구한다.
            var isShippingTarget = target is "Android" or "WebGL";
            var message = $"프로덕션 버킷의 solitaire/{target}/ 에 업로드합니다.";
            if (isShippingTarget)
                message += "\n\n⚠️ 배포 플랫폼입니다. 정식 배포는 release.yml / Content Update 워크플로를 사용하세요."
                    + "\n수동 업로드는 라이브 카탈로그를 덮어쓸 수 있고, content_state가 GitHub Release 자산과 어긋납니다.";
            if (!EditorUtility.DisplayDialog("Remote Upload", message, "업로드", "취소"))
            {
                lastRunSummary = "업로드 취소됨.";
                return;
            }

            var repoRoot = Directory.GetParent(Application.dataPath)!.FullName;
            var scriptPath = Path.Combine(repoRoot, "tools", "upload-addressables.sh");
            if (!File.Exists(scriptPath))
            {
                lastRunSummary = $"스크립트 없음: {scriptPath}";
                Debug.LogError($"[RemoteUpload] {lastRunSummary}");
                return;
            }

            var bashPath = ResolveBashPath();
            if (bashPath == null)
            {
                lastRunSummary = "bash를 찾지 못함 — Git for Windows 설치 필요.";
                Debug.LogError($"[RemoteUpload] {lastRunSummary}");
                return;
            }

            var psi = new ProcessStartInfo
            {
                FileName = bashPath,
                Arguments = $"\"{scriptPath}\" {target}",
                WorkingDirectory = repoRoot,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            // 크리덴셜은 argv가 아니라 자식 프로세스 환경으로만 전달한다 (프로세스 목록 노출 방지).
            psi.EnvironmentVariables["R2_ACCOUNT_ID"] = Resolve(accountId, "R2_ACCOUNT_ID");
            psi.EnvironmentVariables["R2_ACCESS_KEY_ID"] = Resolve(accessKeyId, "R2_ACCESS_KEY_ID");
            psi.EnvironmentVariables["R2_SECRET_ACCESS_KEY"] = Resolve(secretAccessKey, "R2_SECRET_ACCESS_KEY");
#if !UNITY_EDITOR_WIN
            // Finder 실행 에디터는 launchd PATH만 가진다 — CI action과 같은 이유로 homebrew 경로 선행.
            psi.EnvironmentVariables["PATH"] =
                "/opt/homebrew/bin:/usr/local/bin:" + (Environment.GetEnvironmentVariable("PATH") ?? "");
#endif

            var stdout = new StringBuilder();
            var stderr = new StringBuilder();
            try
            {
                EditorUtility.DisplayProgressBar("Remote Upload", $"{target} 업로드 중...", 0.5f);
                using var process = new Process { StartInfo = psi };
                process.OutputDataReceived += (_, e) => { if (e.Data != null) lock (stdout) stdout.AppendLine(e.Data); };
                process.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (stderr) stderr.AppendLine(e.Data); };
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (!process.WaitForExit(UploadTimeoutMs))
                {
                    KillProcessTree(process);
                    lastRunSummary = "업로드 타임아웃(10분)으로 중단. 버킷 상태 미확정 — 재실행 전 R2 확인 권장.";
                    Debug.LogError($"[RemoteUpload] {lastRunSummary}\n{stderr}");
                    return;
                }
                // 타임드 WaitForExit는 비동기 출력 핸들러 완료를 보장하지 않는다 — 무인자 호출로 플러시.
                process.WaitForExit();

                string stdoutText, stderrText;
                lock (stdout) stdoutText = stdout.ToString();
                lock (stderr) stderrText = stderr.ToString();

                if (process.ExitCode == 0)
                {
                    lastRunSummary = $"업로드 성공: {target}\n{LastLine(stdoutText)}";
                    Debug.Log($"[RemoteUpload] {stdoutText}");
                }
                else
                {
                    lastRunSummary = $"업로드 실패 (exit {process.ExitCode}): {LastLine(stderrText)}";
                    Debug.LogError($"[RemoteUpload] exit {process.ExitCode}\n{stdoutText}\n{stderrText}");
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // netstandard2.1 BCL엔 Kill(entireProcessTree)가 없다 — bash만 죽이면 자식 aws가
        // 계속 돌므로 OS 도구로 프로세스 트리를 종료한다.
        private static void KillProcessTree(Process process)
        {
#if UNITY_EDITOR_WIN
            using var killer = Process.Start(new ProcessStartInfo
            {
                FileName = "taskkill",
                Arguments = $"/T /F /PID {process.Id}",
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            killer?.WaitForExit(10_000);
#else
            using var killer = Process.Start(new ProcessStartInfo
            {
                FileName = "/usr/bin/pkill",
                Arguments = $"-TERM -P {process.Id}",
                UseShellExecute = false,
                CreateNoWindow = true,
            });
            killer?.WaitForExit(10_000);
            process.Kill();
#endif
        }

        private static string Resolve(string fieldValue, string envName) =>
            !string.IsNullOrEmpty(fieldValue) ? fieldValue : (Environment.GetEnvironmentVariable(envName) ?? "");

        private static string LastLine(string text)
        {
            var lines = text.TrimEnd().Split('\n');
            return lines.Length > 0 ? lines[^1] : "";
        }

        private static string ResolveBashPath()
        {
#if UNITY_EDITOR_WIN
            var candidates = new List<string>();
            foreach (var root in new[]
                     {
                         Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                         Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                         Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
                     })
            {
                if (!string.IsNullOrEmpty(root))
                    candidates.Add(Path.Combine(root, "Git", "bin", "bash.exe"));
            }
            foreach (var candidate in candidates)
                if (File.Exists(candidate)) return candidate;

            // PATH 폴백. System32\bash.exe는 WSL(리눅스 환경)이라 제외 — Git Bash가 아니면 스크립트 전제가 깨진다.
            var pathDirs = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';');
            foreach (var dir in pathDirs)
            {
                if (dir.IndexOf("System32", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                var probe = Path.Combine(dir.Trim(), "bash.exe");
                if (File.Exists(probe)) return probe;
            }
            return null;
#else
            return "/bin/bash";
#endif
        }
    }
}
