using Godot;
using System;

public partial class MainMenu : Node
{
	private GameController gameController;
	private Button join;
	private Button createGame;
	private Label errorLabel;

	//SUBMENUS
	private JoinMenu joinMenu;
	private CreateMenu createMenu;


	public override void _Ready()
	{
		join = GetNode<Button>("Join");
		createGame = GetNode<Button>("Create");

		join.Pressed += OnJoinButtonPressed;
		createGame.Pressed += OnCreateButtonPressed;

		joinMenu = GetNode<JoinMenu>("JoinMenu");
		joinMenu.Visible = false;
		
		createMenu = GetNode<CreateMenu>("CreateMenu");
		createMenu.Visible = false;
		
		errorLabel = GetNodeOrNull<Label>("ErrorLabel");
		if(errorLabel == null){
			GD.PushError("FATAL ERROR: ErrorLabel does not exist!");
			GetTree().Quit(1);
			return;
		}
		
		createMenu.CreateButtonPressed += OnCreateGame;
		joinMenu.JoinButtonPressed += OnJoinGame;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		
	}

	private void OnJoinButtonPressed()
	{
		joinMenu.Visible = true;
	}

	private void OnCreateButtonPressed()
	{
		createMenu.Visible = true;
	}
	
	private void OnCreateGame(int port, int maxPlayers){
		if(!gameController.CreateGame(port, maxPlayers)){
			SetErrorLabel("Could not create server!", Colors.Red);
			return;
		}
		gameController.InstantiateWorld(true);
	}

	private void OnJoinGame(string ip, int port){
		if(!gameController.JoinGame(ip, port)){
			SetErrorLabel("Could not initialize connection!", Colors.Red);
			return;
		}
		SetErrorLabel("Connecting to server...", Colors.Green);
	}
	
	public void SetErrorLabel(string text, Color color){
		if(errorLabel == null) return;
		errorLabel.Modulate = color;
		errorLabel.Text = text;
	}

	public void SetGameController(GameController gameController_){
		gameController = gameController_;
	}
}
