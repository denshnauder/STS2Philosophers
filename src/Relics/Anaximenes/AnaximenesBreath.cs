using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace STS2Philosophers;

public sealed class AnaximenesBreath : RelicModel
{
    private const string RedesignedModeToken = "REDESIGNED";
    private AnaximenesBreathPracticeState _practice;
    private string _breathModePayload = string.Empty;
    private int _bankedEnergyAmount;

    public override RelicRarity Rarity => RelicRarity.None;
    public override string PackedIconPath => "res://STS2Philosophers/images/anaximenes_breath.svg";
    protected override string PackedIconOutlinePath => "res://STS2Philosophers/images/anaximenes_breath_outline.svg";
    protected override string BigIconPath => PackedIconPath;
    public override bool ShowCounter => Owner?.PlayerCombatState is not null;
    public override int DisplayAmount => IsRedesigned
        ? (_practice.BankedTurn > _practice.RedeemedTurn ? _bankedEnergyAmount : 0)
        : (_practice.BankedTurn > _practice.RedeemedTurn ? 1 : 0);

    public override EventModel ModifyNextEvent(EventModel nextEvent) =>
        NativeQuestionNodeEvents.ModifyNextEvent(this, nextEvent);

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public string BreathModePayload
    {
        get => _breathModePayload;
        private set
        {
            AssertMutable();
            _breathModePayload = string.Equals(value, RedesignedModeToken, StringComparison.Ordinal)
                ? RedesignedModeToken
                : string.Empty;
        }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int BankedEnergyAmount
    {
        get => _bankedEnergyAmount;
        private set { AssertMutable(); _bankedEnergyAmount = Math.Clamp(value, 0, 2); }
    }

    internal bool IsRedesigned => string.Equals(_breathModePayload, RedesignedModeToken, StringComparison.Ordinal);

    internal void ConfigureRedesigned()
    {
        AssertMutable();
        _breathModePayload = RedesignedModeToken;
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int BankedTurn
    {
        get => _practice.BankedTurn;
        private set { AssertMutable(); _practice.BankedTurn = Math.Max(0, value); }
    }

    [SavedProperty(SerializationCondition.SaveIfNotTypeDefault)]
    public int RedeemedTurn
    {
        get => _practice.RedeemedTurn;
        private set { AssertMutable(); _practice.RedeemedTurn = Math.Max(0, value); }
    }

    public override Task BeforeCombatStart()
    {
        _practice.Reset();
        _bankedEnergyAmount = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }

    public override Task BeforeFlush(PlayerChoiceContext choiceContext, Player player)
    {
        if (player == Owner && Owner.PlayerCombatState is { } combat
            && _practice.TryBank(combat.TurnNumber, combat.Energy))
        {
            if (IsRedesigned)
                _bankedEnergyAmount = Math.Clamp((int)combat.Energy, 1, 2);
            Flash();
            InvokeDisplayAmountChanged();
        }
        return Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Owner.PlayerCombatState is not { } combat
            || !_practice.TryRedeem(combat.TurnNumber)) return;
        Flash();
        if (IsRedesigned)
        {
            int energyGain = Math.Clamp(_bankedEnergyAmount, 1, 2);
            _bankedEnergyAmount = 0;
            InvokeDisplayAmountChanged();
            await PlayerCmd.GainEnergy(energyGain, Owner);
            await CardPileCmd.Draw(choiceContext, 2m, Owner);
            await CreatureCmd.GainBlock(Owner.Creature, 8m, ValueProp.Unpowered, null, fast: true);
            return;
        }
        InvokeDisplayAmountChanged();
        await PlayerCmd.GainEnergy(1m, Owner);
        await CardPileCmd.Draw(choiceContext, 1m, Owner);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _practice.Reset();
        _bankedEnergyAmount = 0;
        InvokeDisplayAmountChanged();
        return Task.CompletedTask;
    }
}
