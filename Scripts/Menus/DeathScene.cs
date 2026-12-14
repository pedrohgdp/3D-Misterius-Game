using Godot;
using System;

public partial class DeathScene : Node
{
	private PackedScene menuScene = GD.Load<PackedScene>("res://Scenes/MainMenu/MainMenu.tscn");
	private Button returnMenu;
	private Node mainMenu;

	public override void _Ready()
	{
		returnMenu = GetNodeOrNull<Button>("ReturnMenu");
		if(returnMenu == null)
		{
			GD.PushError("FATAL ERROR: ReturnMenu does not exist!");
			GetTree().Quit(1);
			return;
		}

		returnMenu.Pressed += OnReturnMenuPressed;
	}

	public void OnReturnMenuPressed()
	{
		mainMenu = menuScene.Instantiate();
		AddChild(mainMenu);
		QueueFree();
	}
}
