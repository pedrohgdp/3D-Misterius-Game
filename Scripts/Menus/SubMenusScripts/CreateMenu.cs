using Godot;
using System;

public partial class CreateMenu : Control
{
	[Signal]
	public delegate void CreateButtonPressedEventHandler(int port, int maxPlayers);
	
	private Button createBtn;
	private TextEdit port;
	private TextEdit maxPlayersText;
	
	public override void _Ready(){
		createBtn = GetNodeOrNull<Button>("Create");
		if(createBtn == null){
			GD.PushError("FATAL ERROR: Create button doesnt exist!");
			GetTree().Quit(1);
			return;
		}
		
		createBtn.Pressed += OnCreateButtonPressed;
		
		port = GetNodeOrNull<TextEdit>("Port");
		if(port == null){
			GD.PushError("FATAL ERROR: Port TextEdit doesnt exist!");
			GetTree().Quit(1);
			return;
		}
		
		maxPlayersText = GetNodeOrNull<TextEdit>("MaxPlayers");
		if(maxPlayersText == null){
			GD.PushError("FATAL ERROR: MaxPlayers TextEdit doesnt exist!");
			GetTree().Quit(1);
			return;
		}
		
		port.TextChanged += OnPortTextChanged;
		maxPlayersText.TextChanged += OnMaxPlayersTextChanged;
	}
	
	public override void _Input(InputEvent @event)
	{
		if(!Visible) return;

		if (@event is InputEventKey eventKey)
		{
			if(eventKey.Pressed && eventKey.Keycode == Key.Escape)
			{
				Visible = false;
				GetViewport().SetInputAsHandled();
			}
		}
	}
	
	public void OnCreateButtonPressed(){
		int portValue = GetPort();
		int maxPlayersInt = GetPlayers();
		if(portValue == -1 || maxPlayersInt == -1) return;
		
		EmitSignal(SignalName.CreateButtonPressed, portValue, maxPlayersInt);
		Visible = false;
	}
	
	private int GetPort(){
		string text = port.Text.Trim();
		if(!int.TryParse(text, out int result) || result < 1 || result > 65535){
			port.PlaceholderText  = "Enter a valid port (1-65535)";
			port.Modulate = Colors.Red;
			return -1;
		}
		
		port.Modulate = Colors.White;
		return result;
	}
	
	private int GetPlayers()
	{
		string text = maxPlayersText.Text.Trim();

		if (!int.TryParse(text, out int result) || result < 1)
		{
			maxPlayersText.PlaceholderText = "Enter a valid number > 1";
			maxPlayersText.Modulate = Colors.Red;
			return -1;
		}

		maxPlayersText.Modulate = Colors.White;
		return result;
	}
	
	private void OnMaxPlayersTextChanged(){
		maxPlayersText.Modulate = Colors.White;
	}
		
	private void OnPortTextChanged(){
		port.Modulate = Colors.White;
	}
}
