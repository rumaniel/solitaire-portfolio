using Cysharp.Threading.Tasks;
using R3;

namespace Service.DailyService
{
    /// <summary>The evening reminder for a Daily Challenge that is not cleared yet. Off until the player turns
    /// it on.</summary>
    public interface IDailyReminderService
    {
        /// <summary>False where the platform has no local notifications; the UI hides its controls then.</summary>
        bool IsSupported { get; }

        bool IsEnabled { get; }
        Observable<bool> OnEnabledChanged { get; }

        /// <summary>Asks for the system permission and, when granted, turns the reminder on.</summary>
        /// <returns>False when the player or the system refused.</returns>
        UniTask<bool> EnableAsync();

        void Disable();

        /// <summary>True while the one-time "want a reminder?" prompt is still owed: the reminder is supported,
        /// off, and the prompt has never been shown.</summary>
        bool ShouldOfferPrompt { get; }

        void MarkPromptShown();
    }
}
