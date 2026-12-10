using Godot;
using System;
using System.Collections.Generic;

public partial class GameController : Node
{
	//Scenes
	private PackedScene mainMenuScene = GD.Load<PackedScene>("res://Scenes/MainMenu/MainMenu.tscn");

	private PackedScene worldScene = GD.Load<PackedScene>("res://Scenes/World/World.tscn");

	// --------
	
	private MainMenu mainMenu;
	private World world;
	
	public override void _Ready()
	{
		mainMenu = mainMenuScene.Instantiate<MainMenu>();
		AddChild(mainMenu);
		mainMenu.SetGameController(this);

		Multiplayer.ConnectedToServer += OnConnectedToServer;
		Multiplayer.ConnectionFailed += OnConnectionFailed;
	}

	public override void _Process(double delta)
	{
	}

	public bool CreateGame(int port, int maxPlayers){
		var peer = new ENetMultiplayerPeer();
		var error = peer.CreateServer(port, maxPlayers);

		if(error != Error.Ok) return false;

		Multiplayer.MultiplayerPeer = peer;
		
		return true;
	}

	public bool JoinGame(string ip, int port){
		var peer = new ENetMultiplayerPeer();
		var error = peer.CreateClient(ip, port);

		if(error != Error.Ok) return false;

		Multiplayer.MultiplayerPeer = peer;

		return true;
	}

	public void InstantiateWorld(bool isHost){
		world = worldScene.Instantiate<World>();

		AddChild(world);

		int id = (int) Multiplayer.GetUniqueId();
		
		if(!isHost){
			//Pede para entrar
			//Servidor cria jogador usando id
			//Avisa para todos atualizar a lista de jogador
			return;
		}
		world.Initialize(id);
		mainMenu.QueueFree();
	}

	public void OnConnectedToServer(){
		mainMenu.SetErrorLabel("Connected to server!", Colors.Green);
		InstantiateWorld(false);
	}

	public void OnConnectionFailed(){
		mainMenu.SetErrorLabel("Error to connect in server!", Colors.Red);
	}
}
