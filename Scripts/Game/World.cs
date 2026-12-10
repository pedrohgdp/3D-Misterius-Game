using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class World : Node
{
	private PackedScene playerScene = GD.Load<PackedScene>("res://Scenes/Entities/Player.tscn");
	
	private Dictionary<int, Player> players = new();

    private void CreatePlayer(int id)
    {
        if (players.ContainsKey(id))
            return;

        Player player = playerScene.Instantiate<Player>();
        player.SetMultiplayerAuthority(id);
		player.GetNode("ServerSync").SetMultiplayerAuthority(1);
        players.Add(id, player);
		player.Name = id.ToString();
        AddChild(player);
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

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	public void RequestJoin()
	{
		if (!Multiplayer.IsServer()) return;

		CreatePlayer(Multiplayer.GetRemoteSenderId());
		Rpc(nameof(UpdatePlayers), players.Keys.ToArray());
	}

	[Rpc(MultiplayerApi.RpcMode.Authority)]
	public void UpdatePlayers(int[] ids)
	{
		foreach (int id in ids)
        {
            CreatePlayer(id);
        }
	}
}
