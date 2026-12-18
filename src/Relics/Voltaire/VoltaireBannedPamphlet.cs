using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【禁印小册】 (VoltaireBannedPamphlet):
/// At the start of each turn, draw 1 extra card.
/// Whenever you draw an Unplayable Status or Curse card, gain 6 Block and deal 8 damage to ALL enemies.
/// </summary>
public sealed class VoltaireBannedPamphlet : RelicModel
{
    public const int ExtraHandDraw = 1;
    public const int BlockReward = 6;
    public const int AllEnemyDamage = 8;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        IsMutable && player == Owner ? count + ExtraHandDraw : count;

    public override async Task AfterCardDrawn(
        PlayerChoiceContext choiceContext,
        CardModel card,
        bool fromHandDraw)
    {
        if (!IsMutable || Owner is null || card.Owner != Owner) return;
        if (!IsUnplayableStatusOrCurse(card)) return;

        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, BlockReward, ValueProp.Unpowered, cardPlay: null, fast: true);
        if (Owner.Creature.CombatState is { } combat)
        {
            var targets = combat.Enemies.Where(enemy => enemy.IsAlive).ToArray();
            if (targets.Length > 0)
            {
                foreach (var target in targets)
                {
                    await CreatureCmd.Damage(choiceContext, target, AllEnemyDamage,
                        ValueProp.Unpowered, null, null);
                }
            }
        }
    }

    internal static bool IsUnplayableStatusOrCurse(CardModel card) =>
        card.Type is CardType.Status or CardType.Curse
        && card.Keywords.Contains(CardKeyword.Unplayable);
}
