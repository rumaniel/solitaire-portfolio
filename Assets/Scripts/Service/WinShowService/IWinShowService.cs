using Model.Game;

namespace Service.WinShowService
{
    /// <summary>Decides which show the next win plays.</summary>
    public interface IWinShowService
    {
        /// <summary>Takes the next show: three wins in a row see all three, and none plays twice running.</summary>
        WinShowKind Next();
    }
}
