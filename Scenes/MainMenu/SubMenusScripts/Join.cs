using Godot;
using System;

public partial class Join : Control
{
    public override void _Input(InputEvent @event)
    {
		if(!Visible) return;

		if (@event is InputEventKey eventKey)
		{
			if(eventKey.Pressed && eventKey.Keycode == Key.Escape)
			{
				Visible = false;
			}
		}

    }
}
