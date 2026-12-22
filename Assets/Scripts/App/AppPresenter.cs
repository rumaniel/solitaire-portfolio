using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using VContainer;
using VContainer.Unity;
using Service.LocalizationService;
using Service.UserService;
using Service.RouteService;
using Service.SkinService;
using Service.TableThemeService;
using UnityEngine.SceneManagement;

namespace App
{
    public class AppPresenter : IStartable
    {
        [Inject] private IUserService UserService { get; set; }
        [Inject] private IRouteService RouteService { get; set; }
        [Inject] private ILocalizationService LocalizationService { get; set; }
        [Inject] private ISkinService SkinService { get; set; }
        [Inject] private ITableThemeService TableThemeService { get; set; }
        [Inject] private AppLifetimeScope AppScope { get; set; }

        public async void Start()
        {
            Application.targetFrameRate = 60;

            UserService.Initialize();
            await LocalizationService.InitializeAsync();

            // Boundary defense: SkinService already swaps an unloadable *saved* skin for the default;
            // what reaches here is the default itself failing (a build bug). It must NOT freeze app
            // startup — surface the error and continue routing.
            try
            {
                await SkinService.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            // Boundary defense: same contract as skins — a failing default theme must not freeze startup.
            try
            {
                await TableThemeService.InitializeAsync();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            RouteService.Initialize(async path =>
            {
                // 씬 root scope(SceneBase)가 Awake에서 AppScope를 부모로 찾도록 로드 구간에만
                // 전역 parent 스택에 push한다. Dispose 없이 push만 하면 정적 스택에 남아
                // domain reload를 끈 Play Mode 재진입마다 파괴된 scope가 누적된다.
                using (LifetimeScope.EnqueueParent(AppScope))
                {
                    await SceneManager.LoadSceneAsync(path).ToUniTask();
                }
            });

            // Stats / Achievement / GPGS init + Firebase Auth는 모두 LoginPresenter의
            // consent 게이트 뒤에서 실행. App은 Localization만 끝내고 Login으로 라우팅.
            await RouteService.NavigateAsync("Login", useBlocker: false);
        }
    }
}
