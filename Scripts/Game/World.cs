using Godot;
using System;
using System.Collections.Generic;

public partial class World : Node
{
	private PackedScene playerScene = GD.Load<PackedScene>("res://Scenes/Entities/Player.tscn");
	
	private Dictionary<int, Player> players = new();

	public void RemovePlayer(int peerId)
	{
		if (!players.TryGetValue(peerId, out Player player))
			return;
			
		players.Remove(peerId);
		player.QueueFree();
	}
	
	public void Initialize(int hostId){
		if(players.ContainsKey(hostId)) return;

		Player player = playerScene.Instantiate<Player>();
		player.SetMultiplayerAuthority(hostId);
		players.Add(hostId, player);
		AddChild(player);
	}
}
