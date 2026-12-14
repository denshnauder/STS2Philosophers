using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace STS2Philosophers;

public sealed class MontesquieuThreeCabinetCharter : RelicModel
{
    private const string InterlockVarName = "Interlock";
    private const string DivisionPayloadValue = "division";
    private const string InterlockPayloadValue = "interlock";

    private string _charterVariantPayload = string.Empty;
    private MontesquieuThreeCabinetCharterState _state;

    public override RelicRarity Rarity => RelicRarity.None;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new BoolVar(InterlockVarName, false)];

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    public override bool ShowCounter => CombatManager.Instance.IsInProgress
        && IsMutable
        && ResolveVariant() == MontesquieuCharterVariant.Interlock;

    public override int DisplayAmount => IsMutable && ResolveVariant() == MontesquieuCharterVariant.Interlock
        ? Math.Max(0, MontesquieuThreeCabinetCharterState.InterlockMaxTriggersPerCombat - _state.InterlockTriggersThisCombat)
        : 0;

    public override string PackedIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/plato_civic_seal_outline.svg";

    protected override string BigIconPath => "res://STS2Philosophers/images/plato_civic_seal.svg";

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string CharterVariantPayload
    {
        get => _charterVariantPayload;
        private set
        {
            AssertMutable();
            _charterVariantPayload = value ?? string.Empty;
            SyncDynamicVars();
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int LastEvaluatedTurn
    {
        get => _state.LastEvaluatedTurn;
        private set
        {
            AssertMutable();
            _state.RestoreLastEvaluatedTurn(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public bool CombatArtifactGranted
    {
        get => _state.CombatArtifactGranted;
        private set
        {
            AssertMutable();
            _state.RestoreCombatArtifactGranted(value);
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int InterlockTriggersThisCombat
    {
        get => _state.InterlockTriggersThisCombat;
        private set
        {
            AssertMutable();
            _state.RestoreInterlockTriggersThisCombat(value);
            InvokeDisplayAmountChanged();
        }
    }

    internal void ConfigureVariant(MontesquieuCharterVariant variant)
    {
        CharterVariantPayload = variant == MontesquieuCharterVariant.Interlock
            ? InterlockPayloadValue
            : DivisionPayloadValue;
    }

    public MontesquieuCharterVariant ResolveVariant() =>
        string.Equals(_charterVariantPayload, InterlockPayloadValue, StringComparison.Ordinal)
            ? MontesquieuCharterVariant.Interlock
            : MontesquieuCharterVariant.Division;

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        SyncDynamicVars();
    }

    private void SyncDynamicVars()
    {
        if (DynamicVars.ContainsKey(InterlockVarName) && DynamicVars[InterlockVarName] is BoolVar interlockVar)
            interlockVar.BoolVal = ResolveVariant() == MontesquieuCharterVariant.Interlock;
    }

    public override Task BeforeCombatStart()
    {
        _state.BeginCombat();
        SyncDynamicVars();
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        if (side != CombatSide.Player
            || !participants.Contains(Owner.Creature)
            || Owner.PlayerCombatState is not { } playerCombatState)
            return;

        if (ResolveVariant() == MontesquieuCharterVariant.Interlock
            && playerCombatState.TurnNumber == 1
            && _state.TryClaimCombatStartArtifact())
        {
            Flash();
            await PowerCmd.Apply<ArtifactPower>(
                choiceContext,
                Owner.Creature,
                MontesquieuThreeCabinetCharterState.InterlockArtifactAmount,
                Owner.Creature,
                null);
            InvokeDisplayAmountChanged();
        }
        else if (ResolveVariant() == MontesquieuCharterVariant.Division)
        {
            _state.ClearTurnDiscounts();
        }
    }

    public override async Task AfterPlayerTurnStartLate(
        PlayerChoiceContext choiceContext,
        Player player)
    {
        if (player != Owner
            || ResolveVariant() != MontesquieuCharterVariant.Division
            || Owner.PlayerCombatState is not { } combatState
            || !_state.TryBeginDivisionTurn(combatState.TurnNumber))
            return;

        List<CardModel> attacks = [];
        List<CardModel> skills = [];
        bool hasPower = false;
        foreach (CardModel card in combatState.Hand.Cards)
        {
            switch (card.Type)
            {
                case CardType.Attack:
                    attacks.Add(card);
                    break;
                case CardType.Skill:
                    skills.Add(card);
                    break;
                case CardType.Power:
                    hasPower = true;
                    break;
            }
        }

        if (attacks.Count == 0 || skills.Count == 0)
            return;

        CardModel chosenAttack = PickRandom(attacks);
        CardModel chosenSkill = PickRandom(skills);
        _state.SetDivisionDiscounts(chosenAttack, chosenSkill);
        Flash();
        if (hasPower)
            await CardPileCmd.Draw(choiceContext, 1m, Owner);
    }

    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        decimal cost,
        out decimal modifiedCost)
    {
        modifiedCost = cost;
        if (card.Owner != Owner
            || card.EnergyCost.CostsX
            || ResolveVariant() != MontesquieuCharterVariant.Division
            || Owner.PlayerCombatState is not { } combatState
            || !_state.IsDiscountedForTurn(combatState.TurnNumber, card))
            return false;

        modifiedCost = Math.Max(0m, cost - 1m);
        return modifiedCost != cost;
    }

    public override async Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? applier,
        CardModel? cardSource)
    {
        if (ResolveVariant() != MontesquieuCharterVariant.Interlock
            || power is not ArtifactPower
            || power.Owner != Owner.Creature
            || amount >= 0m
            || !_state.TryConsumeInterlockTrigger())
            return;

        Flash();
        InvokeDisplayAmountChanged();
        await PlayerCmd.GainEnergy(MontesquieuThreeCabinetCharterState.InterlockEnergyReward, Owner);
        await CardPileCmd.Draw(choiceContext, MontesquieuThreeCabinetCharterState.InterlockDrawReward, Owner);
        if (Owner.Creature.CombatState is { } combat)
        {
            foreach (Creature enemy in combat.Enemies.Where(e => e.IsAlive).ToArray())
            {
                await PowerCmd.Apply<WeakPower>(
                    choiceContext,
                    enemy,
                    MontesquieuThreeCabinetCharterState.InterlockWeakAmount,
                    Owner.Creature,
                    null);
            }
        }
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Contains(Owner.Creature))
            _state.ClearTurnDiscounts();
        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _state.EndCombat();
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    private CardModel PickRandom(List<CardModel> candidates)
    {
        if (candidates.Count == 1) return candidates[0];
        var rng = Owner.RunState?.Rng?.CombatCardSelection;
        int index = rng is not null ? rng.NextInt(candidates.Count) : 0;
        return candidates[index];
    }
}
