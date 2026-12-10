using Godot;
using System;
using System.Net;

public partial class JoinMenu : Control
{
	[Signal]
	public delegate void JoinButtonPressedEventHandler(string ip, int port);
	
	private Button joinBtn;
	private TextEdit ip;
	private TextEdit port;
	
	public override void _Ready(){
		joinBtn = GetNodeOrNull<Button>("Join");
		if(joinBtn == null){
			GD.PushError("FATAL ERROR: Join button doesnt exist!");
			GetTree().Quit(1);
			return;
		}
		
		joinBtn.Pressed += OnJoinButtonPressed;
		
		ip = GetNodeOrNull<TextEdit>("Ip");
		if(ip == null){
			GD.PushError("FATAL ERROR: Ip TextEdit doesnt exist!");
			GetTree().Quit(1);
			return;
		}
		
		port = GetNodeOrNull<TextEdit>("Port");
		if(port == null){
			GD.PushError("FATAL ERROR: Port TextEdit doesnt exist!");
			GetTree().Quit(1);
			return;
		}
		
		ip.TextChanged += OnIpTextChanged;
		port.TextChanged += OnPortTextChanged;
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
	
	public void OnJoinButtonPressed(){
		string ip = GetIp();
		int port = GetPort();
		if(ip == -1 || port == -1) return;
		
		EmitSignal(SignalName.JoinButtonPressed, ip, port);
		Visible = false;
	}
	
	private string GetIp()
	{
	    string text = ip.Text.Trim();

	    if (!text.Contains('.'))
	    {
	        if (text.Length != 12 || !long.TryParse(text, out _))
	        {
	            ip.Modulate = Colors.Red;
	            return "";
	        }

	        text = $"{text[..3]}.{text[3..6]}.{text[6..9]}.{text[9..12]}";
	    }

	    if (!IPAddress.TryParse(text, out IPAddress address) ||
	        address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
	    {
	        ip.Modulate = Colors.Red;
	        return "";
	    }

	    ip.Modulate = Colors.White;
	    return address.ToString();
	}
	
	private int GetPort()
	{
		string text = port.Text.Trim();

		if (!int.TryParse(text, out int result) || result < 1 || result > 65535)
		{
			port.PlaceholderText = "Enter a valid number > 1";
			port.Modulate = Colors.Red;
			return -1;
		}

		port.Modulate = Colors.White;
		return result;
	}
	
	private void OnPortTextChanged(){
		port.Modulate = Colors.White;
	}
		
	private void OnIpTextChanged(){
		ip.Modulate = Colors.White;
	}
}
