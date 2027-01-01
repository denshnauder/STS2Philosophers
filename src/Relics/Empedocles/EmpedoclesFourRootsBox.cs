using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace STS2Philosophers;

/// <summary>
/// 【四根陶盒】 (EmpedoclesFourRootsBox):
/// At the start of each turn, randomly gain 2 of: 3 Vigor, 3 Stretch, 2 Regen, 3 Plating.
/// If you play at least 3 cards this turn, gain the remaining 2 at the end of the turn.
/// </summary>
public sealed class EmpedoclesFourRootsBox : RelicModel
{
    private EmpedoclesFourRootsBoxState _state = new();
    private HashSet<CardPlay>? _callbacks;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _state = _state.Copy();
        if (_callbacks is not null) _callbacks = new(_callbacks, _callbacks.Comparer);
    }

    public override RelicRarity Rarity => RelicRarity.None;

    public override string PackedIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/heraclitus_lyre_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/heraclitus_lyre.svg";

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.BeginCombat();
        _callbacks = null;
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side == CombatSide.Player && Owner is not null && participants.Contains(Owner.Creature))
        {
            _state.BeginTurn();
            _callbacks = null;
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (_state.TurnStartClaimed) return;

        int[] roots = [0, 1, 2, 3];
        for (int i = roots.Length - 1; i > 0; i--)
        {
            int j = Owner.RunState.Rng.CombatCardSelection.NextInt(i + 1);
            (roots[i], roots[j]) = (roots[j], roots[i]);
        }

        if (!_state.TryClaimTurnStart([roots[2], roots[3]])) return;

        Flash();
        await ApplyRootAsync(choiceContext, roots[0]);
        await ApplyRootAsync(choiceContext, roots[1]);
    }

    public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(cardPlay.Player, Owner) || cardPlay.IsAutoPlay)
            return Task.CompletedTask;
        _callbacks ??= new(ReferenceEqualityComparer.Instance);
        if (_callbacks.Add(cardPlay))
            _state.ObserveCardPlayed();
        return Task.CompletedTask;
    }

    public override async Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (!IsMutable || Owner is null || !ReferenceEquals(player, Owner)) return;
        if (!_state.TryClaimTurnEnd(out int[] remaining)) return;

        Flash();
        foreach (int root in remaining)
            await ApplyRootAsync(choiceContext, root);
    }

    private async Task ApplyRootAsync(PlayerChoiceContext choiceContext, int root)
    {
        if (Owner is null) return;
        switch (root)
        {
            case 0:
                await PowerCmd.Apply<VigorPower>(choiceContext, Owner.Creature, EmpedoclesFourRootsBoxState.VigorAmount, Owner.Creature, null);
                break;
            case 1:
                await PowerCmd.Apply<StretchPower>(choiceContext, Owner.Creature, EmpedoclesFourRootsBoxState.StretchAmount, Owner.Creature, null);
                break;
            case 2:
                await PowerCmd.Apply<RegenPower>(choiceContext, Owner.Creature, EmpedoclesFourRootsBoxState.RegenAmount, Owner.Creature, null);
                break;
            case 3:
                await PowerCmd.Apply<PlatingPower>(choiceContext, Owner.Creature, EmpedoclesFourRootsBoxState.PlatingAmount, Owner.Creature, null);
                break;
        }
    }
}
