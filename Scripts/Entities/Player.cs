using Godot;
using System;

public partial class Player : CharacterBody3D
{
	private Camera3D camera;
	private float mouse_sensivity = 0.0002f;
	private float camera_rotation = 0.0f;
	
	public override void _Ready()
	{
		camera = GetNode<Camera3D>("PlayerEyes");
		camera.Rotation = new Vector3(0, 0, 0);
		Input.MouseMode = Input.MouseModeEnum.Captured;
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
	
	public override void _PhysicsProcess(double delta){
		
	}
	
	public override void _Input(InputEvent @event)
	{
		// CAMERA MOTION
		if(@event is InputEventMouseMotion mouseMotion){
			RotateY(-mouseMotion.Relative.X * mouse_sensivity);
			camera.RotateX(-mouseMotion.Relative.Y * mouse_sensivity);
			
			//Limit between -80 and 80
			Vector3 camera_rotation = camera.Rotation;
			camera_rotation.X = Mathf.Clamp(camera_rotation.X, Mathf.DegToRad(-80f), Mathf.DegToRad(80f));
			camera.Rotation = camera_rotation;
		}
	}
}
