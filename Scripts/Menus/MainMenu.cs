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
			errorLabel.Modulate = Colors.Red;
			errorLabel.Text = "Could not create the server, try again!";
			return;
		}

		errorLabel.Modulate = Colors.Green;
		errorLabel.Text = "Creating server...";
		gameController.InstantiateWorld(true);
	}

	private void OnJoinGame(string ip, int port){
		if(!gameController.JoinGame(ip, port)){
			errorLabel.Modulate = Colors.Red;
			errorLabel.Text = "Could not connect to the server, check ip and port and try again!";
			return;
		}

		errorLabel.Modulate = Colors.Green;
		errorLabel.Text = "Connecting to server...";
		gameController.InstantiateWorld(false);
	}
	
	public void SetGameController(GameController gameController_){
		gameController = gameController_;
	}
}
