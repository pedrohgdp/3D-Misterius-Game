using Godot;
using System;

public partial class MainMenu : Node
{
	private GameController gameController;
	private Button join;
	private Button createGame;

	//SUBMENUS
	private Control joinMenu;


	public override void _Ready()
	{
		join = GetNode<Button>("Join");
		createGame = GetNode<Button>("Create");

		join.Pressed += OnJoinButtonPressed;
		createGame.Pressed += OnCreateButtonPressed;

		joinMenu = GetNode<Control>("JoinMenu");
		joinMenu.Visible = false;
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
		
	}
}
