using Godot;
using PlayerTypes;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class World : Node
{
	private PackedScene playerScene = GD.Load<PackedScene>("res://Scenes/Entities/Player.tscn");
	private Dictionary<int, Player> players = new();
	private PackedScene deathScene = GD.Load<PackedScene>("res://Scenes/Death/Death.tscn");
	private Node deathScreen;

	//TYPES -------------
	private Boolean hasAssasin { get; set; } = false;
	private Boolean hasCs { get; set; } = false;
	private Boolean hasHealer { get; set; } = false;
	private Boolean hasShooter { get; set; } = false;
	// TYPES ------------

	public override void _Ready()
	{
		ChildEnteredTree += OnChildEntered;
		ChildExitingTree += OnChildExiting;
	}
	
	private void OnChildEntered(Node node)
	{
		if (node is not Player player) return;

		int id = int.Parse(player.Name);
		players[id] = player;
		player.setNetworkId(id);
		player.OnPlayerDie += () => OnPlayerDied(id);
	}

	private void OnChildExiting(Node node)
	{
		if (node is Player player)
			players.Remove(int.Parse(player.Name));
	}

	private void CreatePlayer(int id)
	{
		if (players.ContainsKey(id)) return;

		Player player = playerScene.Instantiate<Player>();
		player.Name = id.ToString();
		AddChild(player, true);
	}
	
	public void RemovePlayer(int peerId)
	{
		if (!players.TryGetValue(peerId, out Player player))
			return;
			
		players.Remove(peerId);
		player.QueueFree();
	}
	
	public void Initialize(int Id){
		CreatePlayer(Id);
	}

	public void SetPlayersTypes()
	{
		foreach (var p in players)
		{
			Player player = p.Value;
			hasAssasin = player.SetFirstPlayerType(hasAssasin);
		}

		Player.SetFirstPlayerProfession(players);

		int[] ids = players.Keys.ToArray();

		int[] types = players.Values.Select(p => (int)p.getPlayerType()).ToArray();
		
		int[] professions = players.Values.Select(p => (int)p.getPlayerProfession()).ToArray();

		Rpc(nameof(UpdatePlayerStats), ids, professions, types);
	}
	
	private async void OnPlayerDied(int id)
	{
		if (!Multiplayer.IsServer()) return;

		if (id == 1)
		{
			EndMatch();
			return;
		}

		RpcId(id, MethodName.ShowDeathScreen);

		if (!players.Remove(id, out Player player)) return;

		await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
		if (IsInstanceValid(player)) player.QueueFree();
	}

	private async void EndMatch()
	{
		Rpc(MethodName.ReturnToMenu);

		await ToSignal(GetTree().CreateTimer(0.5), SceneTreeTimer.SignalName.Timeout);
		ReturnToMenu();
	}

	// RPC METHODS
	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	public void RequestJoin()
	{
		if (!Multiplayer.IsServer()) return;
		CreatePlayer(Multiplayer.GetRemoteSenderId());
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true)]
	public void UpdatePlayerStats(int[] ids, int[] professions, int[] types)
	{
		for (int i = 0; i < ids.Length; i++)
		{
			if (players.TryGetValue(ids[i], out Player player))
			{
				player.setPlayerProfession((PlayerProfession)professions[i]);
				player.setPlayerTypes((PlayerType)types[i]);
				GD.Print("Profession e type: ", player.getPlayerProfession(), player.getPlayerType());
			}
		}
	}

	[Rpc(MultiplayerApi.RpcMode.Authority,
     TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ReturnToMenu()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;
		Multiplayer.MultiplayerPeer.Close();
		Multiplayer.MultiplayerPeer = new OfflineMultiplayerPeer();
		GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
	}

	[Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true,
		TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void ShowDeathScreen()
	{
		Input.MouseMode = Input.MouseModeEnum.Visible;
		deathScreen = deathScene.Instantiate();
		AddChild(deathScreen);
		var me = GetNodeOrNull<Player>(Multiplayer.GetUniqueId().ToString());
		if (me != null)
		{
			me.GetNode<MultiplayerSynchronizer>("walkSync").PublicVisibility = false;
			me.ProcessMode = ProcessModeEnum.Disabled;
		}
	}

}
