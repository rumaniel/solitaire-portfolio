using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Unity.Android.Types;

namespace Editor.Tools
{
    /// <summary>Headless build entry points invoked via Unity's -executeMethod.</summary>
    public static class CIBuilder
    {
        private const string OutputRoot = "build";

        public static void BuildAndroid()
        {
            ConfigureAndroidSigning();
            ConfigureAndroidDebugSymbols();
            EditorUserBuildSettings.buildAppBundle = true;
            BuildPlayer(BuildTarget.Android, Path.Combine(OutputRoot, "Android", "solitaire.aab"));
        }

        public static void BuildAndroidRelease()
        {
            OverrideAndroidVersionCode();
            ConfigureAndroidSigning();
            ConfigureAndroidDebugSymbols();
            EditorUserBuildSettings.buildAppBundle = true;
            BuildPlayer(BuildTarget.Android, Path.Combine(OutputRoot, "Android", "solitaire.aab"));
        }

        public static void BuildWebGL()
        {
            BuildPlayer(BuildTarget.WebGL, Path.Combine(OutputRoot, "WebGL"));
        }

        /// <summary>Addressables 콘텐츠 신규 빌드(New Build). 산출물은 ServerData/[BuildTarget]/.</summary>
        public static void BuildAddressables()
        {
            var previousProfileId = ApplyAddressablesProfileFromEnv();
            Debug.Log($"[CI] Addressables player version: {AddressableAssetSettingsDefaultObject.Settings.PlayerBuildVersion}");
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            RestoreAddressablesProfile(previousProfileId);
            ExitWithAddressablesResult("build", result);
        }

        /// <summary>배포본 기준 콘텐츠 업데이트. CONTENT_STATE_PATH = 그 릴리스의 addressables_content_state.bin.</summary>
        public static void UpdatePreviousBuild()
        {
            var statePath = Environment.GetEnvironmentVariable("CONTENT_STATE_PATH");
            if (string.IsNullOrEmpty(statePath) || !File.Exists(statePath))
            {
                Debug.LogError($"[CI] CONTENT_STATE_PATH missing or not found: '{statePath}'");
                EditorApplication.Exit(2);
                return;
            }

            // 카탈로그 파일명은 content_state의 playerVersion에서 나오므로(docs §3.3), 현재
            // 체크아웃이 그 릴리스 기준선이 아니면 배포본과 어긋난 델타가 조용히 만들어진다.
            var state = ContentUpdateScript.LoadContentState(statePath);
            if (state == null)
            {
                Debug.LogError($"[CI] content state unreadable: '{statePath}'");
                EditorApplication.Exit(2);
                return;
            }
            if (state.playerVersion != PlayerSettings.bundleVersion)
            {
                Debug.LogError($"[CI] content state playerVersion '{state.playerVersion}' != bundleVersion '{PlayerSettings.bundleVersion}' — checkout the release tag (or a branch from it).");
                EditorApplication.Exit(2);
                return;
            }

            var previousProfileId = ApplyAddressablesProfileFromEnv();
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var result = ContentUpdateScript.BuildContentUpdate(settings, statePath);
            RestoreAddressablesProfile(previousProfileId);
            if (result == null)
            {
                // BuildContentUpdate는 content state 검증 실패 시 null을 반환한다(예: 원격 카탈로그 OFF로 빌드된 릴리스).
                Debug.LogError("[CI] Addressables content update failed: content state validation rejected the build (see errors above).");
                EditorApplication.Exit(1);
                return;
            }
            ExitWithAddressablesResult("content update", result);
        }

        /// <summary>프로필 전환 후 이전 프로필 id 반환. 미지정(null/빈)이면 현 활성 유지. 미존재 프로필이면 throw.</summary>
        // 이전 프로필 id를 반환해 빌드 후 원복할 수 있게 한다 — activeProfileId는 에셋에
        // 직렬화되므로 원복하지 않으면 로컬 실행이 Prod를 워킹트리에 남긴다.
        internal static string ApplyAddressablesProfile(string profileName)
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var previousProfileId = settings.activeProfileId;
            if (string.IsNullOrEmpty(profileName)) return previousProfileId;

            var profileId = settings.profileSettings.GetProfileId(profileName);
            if (string.IsNullOrEmpty(profileId))
                throw new InvalidOperationException($"Addressables profile not found: '{profileName}'");
            settings.activeProfileId = profileId;
            Debug.Log($"[CI] Addressables profile: {profileName}");
            return previousProfileId;
        }

        // ADDRESSABLES_PROFILE 미설정이면 활성 프로필 유지(로컬 개발 기본).
        // CI는 Prod로 지정해 카탈로그/번들 URL에 CDN 호스트를 굽는다.
        private static string ApplyAddressablesProfileFromEnv()
        {
            try
            {
                return ApplyAddressablesProfile(Environment.GetEnvironmentVariable("ADDRESSABLES_PROFILE"));
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"[CI] {e.Message}");
                EditorApplication.Exit(2);
                // Exit가 즉시 종료를 보장하지 않는 호출 경로(비-batch)에서 뒤따르는
                // Restore가 activeProfileId를 지우지 않도록 현 활성 id를 돌려준다.
                return AddressableAssetSettingsDefaultObject.Settings.activeProfileId;
            }
        }

        internal static void RestoreAddressablesProfile(string previousProfileId)
        {
            if (string.IsNullOrEmpty(previousProfileId)) return;
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings.activeProfileId == previousProfileId) return;
            settings.activeProfileId = previousProfileId;
            AssetDatabase.SaveAssets();
        }

        private static void ExitWithAddressablesResult(string operation, AddressablesPlayerBuildResult result)
        {
            var error = result?.Error;
            var succeeded = string.IsNullOrEmpty(error);
            Debug.Log($"[CI] Addressables {operation} {(succeeded ? "Succeeded" : $"Failed: {error}")}");
            EditorApplication.Exit(succeeded ? 0 : 1);
        }

        private static void OverrideAndroidVersionCode()
        {
            var raw = Environment.GetEnvironmentVariable("ANDROID_VERSION_CODE");
            if (!int.TryParse(raw, out var code) || code <= 0)
            {
                Debug.LogError($"[CI] ANDROID_VERSION_CODE missing or invalid: '{raw}'");
                EditorApplication.Exit(2);
                return;
            }
            var current = PlayerSettings.Android.bundleVersionCode;
            PlayerSettings.Android.bundleVersionCode = code;
            AssetDatabase.SaveAssets();
            Debug.Log($"[CI] Android versionCode: {current} -> {code}");
        }

        // Debug symbol settings live in per-user build settings, which CI starts fresh,
        // so without this the AAB ships without symbols and Play Console can't symbolicate IL2CPP crashes.
        private static void ConfigureAndroidDebugSymbols()
        {
            UserBuildSettings.DebugSymbols.level = DebugSymbolLevel.SymbolTable;
            UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.IncludeInBundle;
        }

        // PlayerSettings persists keystore path/alias but not passwords; without
        // env-injected passwords we fall back to the auto-generated debug keystore.
        private static void ConfigureAndroidSigning()
        {
            var keystorePath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
            var keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASSWORD");
            var keyAlias = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_NAME");
            var keyAliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYALIAS_PASSWORD");

            if (string.IsNullOrEmpty(keystorePath) || string.IsNullOrEmpty(keystorePass)
                || string.IsNullOrEmpty(keyAlias) || string.IsNullOrEmpty(keyAliasPass))
            {
                Debug.Log("[CI] Android signing env not set; using debug keystore.");
                PlayerSettings.Android.useCustomKeystore = false;
                return;
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = keystorePass;
            PlayerSettings.Android.keyaliasName = keyAlias;
            PlayerSettings.Android.keyaliasPass = keyAliasPass;
            Debug.Log($"[CI] Android signing: keystore={keystorePath} alias={keyAlias}");
        }

        private static void BuildPlayer(BuildTarget target, string outputPath)
        {
            // Reconcile asset DB with disk after NuGet restore retouches files in
            // Assets/Packages/, otherwise BuildPipeline aborts with "Build asset
            // version error".
            AssetDatabase.Refresh(ImportAssetOptions.Default);
            AssetDatabase.SaveAssets();

            var scenes = EnabledScenePaths();
            if (scenes.Length == 0)
            {
                Debug.LogError($"[CI] No enabled scenes; aborting {target} build.");
                EditorApplication.Exit(2);
                return;
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.None,
            });

            var s = report.summary;
            Debug.Log($"[CI] {target} build {s.result}: size={s.totalSize}B duration={s.totalTime.TotalSeconds:F1}s errors={s.totalErrors} warnings={s.totalWarnings}");
            EditorApplication.Exit(s.result == BuildResult.Succeeded ? 0 : 1);
        }

        private static string[] EnabledScenePaths()
        {
            var list = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled) list.Add(scene.path);
            return list.ToArray();
        }
    }
}
