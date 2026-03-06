using Godot;
using System;
using System.Collections.Generic;

public partial class CombatManager : Node
{
	private static CombatManager _instance;
	public static CombatManager Instance => _instance;

	// Signals
	[Signal] public delegate void TurnCompletedEventHandler(string combatantName);
	[Signal] public delegate void CombatEndedEventHandler(bool playerWon);
	[Signal] public delegate void DamageDealtEventHandler(string attackerName, string targetName, int damage, string moveName);
	[Signal] public delegate void HealAppliedEventHandler(string combatantName, int amount);
	[Signal] public delegate void BuffAppliedEventHandler(string combatantName, string buffName);
	[Signal] public delegate void ChargeStolenEventHandler(string attackerName, string targetName, int amount);
	[Signal] public delegate void EscapeAttemptedEventHandler(bool succeeded);

	private Random _rng = new Random();

	public Combatant Player { get; private set; }
	public Combatant Monster { get; private set; }
	public bool IsPlayerTurn { get; private set; } = true;
	public bool CombatActive { get; private set; } = false;

	public override void _Ready()
	{
		if (_instance != null)
		{
			QueueFree();
			return;
		}
		_instance = this;
		GD.Print("CombatManager ready!");
	}

	public void StartCombat()
	{
		int savedHp = QuestManager.Instance?.LoadPlayerHp(500) ?? 500;
		int savedCharge = QuestManager.Instance?.LoadPlayerCharge(100) ?? 100;
		Player = new Combatant
		{
			Name = "Player",
			MaxHp = 500,
			Hp = savedHp,
			MaxCharge = 100,
			Charge = savedCharge,
			AttackBuffMultiplier = 1.0f,
			AttackBuffTurns = 0,
			Moves = new List<Move>
			{
				new Move { Name = "Slash", ChargeCost = 0, Type = MoveType.Attack, BaseDamage = 30, Description = "Physical attack dealing 30 damage" },
				new Move { Name = "Lumos", ChargeCost = 15, Type = MoveType.Buff, BaseDamage = 0, Description = "Buff attack 1.5x for 3 turns" },
				new Move { Name = "Pyros", ChargeCost = 20, Type = MoveType.Attack, BaseDamage = 45, Description = "Fire attack dealing 45 damage" },
				new Move { Name = "Osmos", ChargeCost = 10, Type = MoveType.Drain, BaseDamage = 15, Description = "Steal 25 Charge, deal 15 damage" },
			}
		};

		Monster = new Combatant
		{
			Name = "Monster",
			MaxHp = 200,
			Hp = 200,
			MaxCharge = 80,
			Charge = 80,
			AttackBuffMultiplier = 1.0f,
			AttackBuffTurns = 0,
			Moves = new List<Move>
			{
				new Move { Name = "Smash", ChargeCost = 0, Type = MoveType.Attack, BaseDamage = 60, Description = "Physical attack dealing 60 damage" },
				new Move { Name = "Roar", ChargeCost = 0, Type = MoveType.Heal, BaseDamage = 0, Description = "Heals 40 HP" },
				new Move { Name = "Ferosyl", ChargeCost = 30, Type = MoveType.Attack, BaseDamage = 80, Description = "Magic attack dealing 80 damage" },
			}
		};

		IsPlayerTurn = true;
		CombatActive = true;
		GD.Print("Combat started!");
	}

	public void ExecutePlayerMove(int moveIndex)
	{
		if (!CombatActive || !IsPlayerTurn) return;
		if (moveIndex < 0 || moveIndex >= Player.Moves.Count) return;

		var move = Player.Moves[moveIndex];
		if (Player.Charge < move.ChargeCost) return;

		Player.Charge -= move.ChargeCost;
		ExecuteMove(Player, Monster, move);

		// Tick player buff
		if (Player.AttackBuffTurns > 0)
		{
			Player.AttackBuffTurns--;
			if (Player.AttackBuffTurns <= 0)
			{
				Player.AttackBuffMultiplier = 1.0f;
			}
		}

		IsPlayerTurn = false;
		EmitSignal(SignalName.TurnCompleted, Player.Name);
	}

	public void ExecuteMonsterMove()
	{
		if (!CombatActive || IsPlayerTurn) return;

		int moveIndex = GetMonsterAIMove();
		var move = Monster.Moves[moveIndex];

		Monster.Charge -= move.ChargeCost;
		ExecuteMove(Monster, Player, move);

		// Tick monster buff
		if (Monster.AttackBuffTurns > 0)
		{
			Monster.AttackBuffTurns--;
			if (Monster.AttackBuffTurns <= 0)
			{
				Monster.AttackBuffMultiplier = 1.0f;
			}
		}

		IsPlayerTurn = true;
		EmitSignal(SignalName.TurnCompleted, Monster.Name);
	}

	private void ExecuteMove(Combatant attacker, Combatant target, Move move)
	{
		switch (move.Type)
		{
			case MoveType.Attack:
				int damage = (int)(move.BaseDamage * attacker.AttackBuffMultiplier);
				target.Hp = Math.Max(0, target.Hp - damage);
				EmitSignal(SignalName.DamageDealt, attacker.Name, target.Name, damage, move.Name);
				GD.Print($"{attacker.Name} used {move.Name}! {damage} damage to {target.Name}!");
				break;

			case MoveType.Buff:
				attacker.AttackBuffMultiplier = 1.5f;
				attacker.AttackBuffTurns = 3;
				EmitSignal(SignalName.BuffApplied, attacker.Name, move.Name);
				GD.Print($"{attacker.Name} used {move.Name}! Attack buffed 1.5x for 3 turns!");
				break;

			case MoveType.Heal:
				int healAmount = 20;
				attacker.Hp = Math.Min(attacker.MaxHp, attacker.Hp + healAmount);
				EmitSignal(SignalName.HealApplied, attacker.Name, healAmount);
				GD.Print($"{attacker.Name} used {move.Name}! Healed {healAmount} HP!");
				break;

			case MoveType.Drain:
				int drainDamage = (int)(move.BaseDamage * attacker.AttackBuffMultiplier);
				target.Hp = Math.Max(0, target.Hp - drainDamage);
				int stolen = Math.Min(25, target.Charge);
				target.Charge -= stolen;
				attacker.Charge = Math.Min(attacker.MaxCharge, attacker.Charge + stolen);
				EmitSignal(SignalName.DamageDealt, attacker.Name, target.Name, drainDamage, move.Name);
				EmitSignal(SignalName.ChargeStolen, attacker.Name, target.Name, stolen);
				GD.Print($"{attacker.Name} used {move.Name}! {drainDamage} damage, stole {stolen} Charge!");
				break;
		}

		// Check win/lose
		if (target.Hp <= 0)
		{
			CombatActive = false;
			bool playerWon = target.Name == "Monster";
			if (playerWon)
			{
				GD.Print("Player wins!");
				var inventory = InventoryManager.GetInstance();
				inventory?.AddItem("Ferosyl Shard", 1);
				QuestManager.Instance?.SavePlayerHp(Player.Hp);
				QuestManager.Instance?.SavePlayerCharge(Player.Charge);
			}
			else
			{
				GD.Print("Player loses!");
				QuestManager.Instance?.SavePlayerHp(Player.MaxHp);
				QuestManager.Instance?.SavePlayerCharge(Player.MaxCharge);
			}
			EmitSignal(SignalName.CombatEnded, playerWon);
		}
	}

	private int GetMonsterAIMove()
	{
		// Prioritize Ferosyl if Charge >= 30 and player HP > 100
		if (Monster.Charge >= 30 && Player.Hp > 100)
			return 2; // Ferosyl

		// Use Roar if HP < 80
		if (Monster.Hp < 80)
			return 1; // Roar

		// Otherwise Smash
		return 0; // Smash
	}

	public bool TryEscape()
	{
		if (!CombatActive || !IsPlayerTurn) return false;

		bool succeeded = _rng.NextDouble() < 0.5;
		EmitSignal(SignalName.EscapeAttempted, succeeded);

		if (succeeded)
		{
			CombatActive = false;
			GD.Print("Player escaped!");
		}
		else
		{
			GD.Print("Escape failed!");
			IsPlayerTurn = false;
			EmitSignal(SignalName.TurnCompleted, Player.Name);
		}

		return succeeded;
	}

	public bool CanPlayerUseMove(int moveIndex)
	{
		if (moveIndex < 0 || moveIndex >= Player.Moves.Count) return false;
		return Player.Charge >= Player.Moves[moveIndex].ChargeCost;
	}

	// GDScript-accessible getters (GDScript can't access C# custom class properties)
	public int GetPlayerHp() => Player?.Hp ?? 0;
	public int GetPlayerMaxHp() => Player?.MaxHp ?? 0;
	public int GetPlayerCharge() => Player?.Charge ?? 0;
	public int GetPlayerMaxCharge() => Player?.MaxCharge ?? 0;
	public int GetPlayerBuffTurns() => Player?.AttackBuffTurns ?? 0;

	public int GetMonsterHp() => Monster?.Hp ?? 0;
	public int GetMonsterMaxHp() => Monster?.MaxHp ?? 0;
	public int GetMonsterCharge() => Monster?.Charge ?? 0;
	public int GetMonsterMaxCharge() => Monster?.MaxCharge ?? 0;

	public bool GetIsPlayerTurn() => IsPlayerTurn;
	public bool GetCombatActive() => CombatActive;
}

public class Combatant
{
	public string Name { get; set; }
	public int MaxHp { get; set; }
	public int Hp { get; set; }
	public int MaxCharge { get; set; }
	public int Charge { get; set; }
	public float AttackBuffMultiplier { get; set; } = 1.0f;
	public int AttackBuffTurns { get; set; } = 0;
	public List<Move> Moves { get; set; } = new List<Move>();
}

public class Move
{
	public string Name { get; set; }
	public int ChargeCost { get; set; }
	public MoveType Type { get; set; }
	public int BaseDamage { get; set; }
	public string Description { get; set; }
}

public enum MoveType
{
	Attack,
	Buff,
	Heal,
	Drain
}
