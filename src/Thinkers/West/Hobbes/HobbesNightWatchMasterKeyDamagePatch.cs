using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

[HarmonyPatch(typeof(CreatureCmd))]
internal static class HobbesNightWatchMasterKeyDamagePatch
{
    internal static IEnumerable<MethodBase> TargetMethods()
    {
        foreach (MethodInfo method in typeof(CreatureCmd).GetMethods(BindingFlags.Public | BindingFlags.Static))
        {
            if (method.Name != nameof(CreatureCmd.Damage)) continue;
            ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Any(p => p.Name == "props" && p.ParameterType == typeof(ValueProp))
                && parameters.Any(p => p.Name == "dealer" && p.ParameterType == typeof(Creature))
                && parameters.Any(p => p.Name == "cardSource" && p.ParameterType == typeof(CardModel))
                && parameters.Any(p => p.Name == "cardPlay" && p.ParameterType == typeof(CardPlay)))
            {
                yield return method;
            }
        }
    }

    [HarmonyPrefix]
    internal static void Prefix(
        ref ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (props.HasFlag(ValueProp.Unblockable)) return;
        if (cardSource is not { Type: CardType.Attack }) return;
        var player = dealer?.Player ?? cardSource.Owner;
        if (player is null) return;
        if (player.Relics.OfType<HobbesNightWatchMasterKey>()
            .Any(relic => relic.ShouldBypassBlock(cardSource, cardPlay)))
        {
            props |= ValueProp.Unblockable;
        }
    }
}
