using System;
using UnityEditor;

namespace Editor.Tools
{
    /// <summary>
    /// 원격 카탈로그 파일명(catalog_&lt;version&gt;)이 되는 Addressables player version.
    /// AddressableAssetSettings의 Player Version Override가 [Editor.Tools.AddressablesPlayerVersion.Current]로 읽는다.
    /// </summary>
    public static class AddressablesPlayerVersion
    {
        /// <summary>현재 빌드 환경의 player version.</summary>
        public static string Current => Resolve(PlayerSettings.bundleVersion, Environment.GetEnvironmentVariable);

        /// <summary>
        /// 태그 v&lt;bundleVersion&gt; push(release.yml)만 bundleVersion을 그대로 쓰고,
        /// 그 밖의 CI 실행은 -ci.&lt;run id&gt;, CI 밖(에디터)은 -dev를 붙인다.
        /// </summary>
        /// <param name="bundleVersion">PlayerSettings.bundleVersion.</param>
        /// <param name="getEnv">환경 변수 조회.</param>
        /// <returns>카탈로그 파일명에 들어갈 player version.</returns>
        public static string Resolve(string bundleVersion, Func<string, string> getEnv)
        {
            // catalog_<bundleVersion>은 배포된 앱이 매 실행 조회하는 라이브 카탈로그다. 그 이름은 릴리스 태그의 커밋을
            // 빌드하는 실행만 가져야 한다 — 같은 버전의 다른 빌드가 이 이름을 쓰면 라이브 카탈로그를 받아 캐시하고, 내용이
            // 다른 자기 로컬 번들을 CRC 불일치로 읽지 못한다 (docs/addressables/remote-content-operations.md §3.6).
            // release.yml도 push일 때만 태그를 checkout하고 수동 실행은 태그를 골라도 main을 빌드하므로, 같은 기준(push)을 쓴다.
            var isReleaseTagPush = getEnv("GITHUB_EVENT_NAME") == "push"
                && getEnv("GITHUB_REF_TYPE") == "tag"
                && getEnv("GITHUB_REF_NAME") == $"v{bundleVersion}";
            if (isReleaseTagPush) return bundleVersion;

            var runId = getEnv("GITHUB_RUN_ID");
            return string.IsNullOrEmpty(runId) ? $"{bundleVersion}-dev" : $"{bundleVersion}-ci.{runId}";
        }
    }
}
