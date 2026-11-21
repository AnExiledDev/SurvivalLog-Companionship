using ExiledToolkit.Game;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;

namespace Companionship.Adapters;

/// <summary>The game's clock. GetTotalSeconds is GetDay() * 86400 plus the seconds into that day (game/buffs-time-actions.md).</summary>
internal static class GameTime
{
    /// <summary>Game seconds since day 0 and the day, or null outside a run.</summary>
    public static (long Now, int Day)? Read()
    {
        var time = GameSingleton.Existing<BattleLogicWorld>()?._GameTimeManager;

        return time == null ? null : (time.GetTotalSeconds(), time.GetDay());
    }
}
