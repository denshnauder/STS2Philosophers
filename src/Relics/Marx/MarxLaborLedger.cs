using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

/// <summary>
/// 【工时账本】 (MarxLaborLedger):
/// Whenever you spend a cumulative 4 Energy, randomly Upgrade 1 card in hand for this combat,
/// gain 2 Regen, and deal 14 damage to ALL enemies.
/// </summary>
public sealed class MarxLaborLedger : RelicModel
{
    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.CopyForRelic();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    private MarxLaborLedgerState _state = new();
    private HashSet<CardPlay>? _callbacks;

    public override int DisplayAmount => _state.AccumulatedEnergySpent;

    public override bool ShowCounter => true;

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/descartes_thinking_lens_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/descartes_thinking_lens.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner)) return;

        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (!_callbacks.Add(cardPlay)) return;

        int spent = Math.Max(0, cardPlay.Resources.EnergySpent);
        if (spent <= 0) return;

        int triggers = _state.RecordEnergySpent(spent);
        InvokeDisplayAmountChanged();
        if (triggers <= 0) return;

        for (int i = 0; i < triggers; i++)
        {
            Flash();
            if (Owner.PlayerCombatState is { } combat)
            {
                List<CardModel> upgradable = combat.Hand.Cards.Where(c => c.IsUpgradable).ToList();
                if (upgradable.Count > 0)
                {
                    int idx = Owner.RunState?.Rng.CombatCardSelection.NextInt(upgradable.Count) ?? 0;
                    CardCmd.Upgrade(upgradable[Math.Clamp(idx, 0, upgradable.Count - 1)]);
                }
            }

            await PowerCmd.Apply<RegenPower>(
                choiceContext,
                Owner.Creature,
                MarxLaborLedgerState.RegenAmount,
                Owner.Creature,
                null);

            if (Owner.Creature.CombatState is { } cs)
            {
                foreach (Creature enemy in cs.Enemies.Where(e => e.IsAlive).ToArray())
                {
                    await CreatureCmd.Damage(
                        choiceContext,
                        enemy,
                        MarxLaborLedgerState.AllEnemiesDamage,
                        ValueProp.Unpowered,
                        null,
                        null);
                }
            }
        }
    }
}
