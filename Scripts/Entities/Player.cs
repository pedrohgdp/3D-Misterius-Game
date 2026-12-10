using Godot;
using PlayerTypes;
using System;

public partial class Player : CharacterBody3D
{
	//SOUNDS 
	[Export]
	private AudioStream playerSteps;
	
	// ---------

	// Player Configs -----------------------------
	[Export]
	private float playerVelocity = 0.0f;
	[Export]
	private float gravity = 0.0f;
	[Export]
	private float jumpForce = 0.0f;
	[Export]
	private float desaceleration = 0.0f;
	[Export]
	private float mouseSens = 0.00010f;
	[Export]
	private float smoothSpeed = 40.0f;
	[Export]
	private bool walking;

	// Player infos ( gun, inventory etc... ) ------------------------------------
	private String playerName { get; set; }
	private int playerId { get; set; }
	[Export]
	private int playerLife { get; set; }
	[Export]
	private int NetworkId { get; set; }

	private PlayerProfession playerProfession;

	private PlayerType playerType;
	// -------------------
 
	// Player Nodes
	private Camera3D head;
	private Label3D playerNameLabel;

	//Player input
	private float horizontalInput = 0.0f;
	private float verticalInput = 0.0f;
	

	// Others
	private AudioStreamPlayer playerSoundPlayer;
	
	public override void _Ready()
	{
		Input.MouseMode = Input.MouseModeEnum.Captured;
	
		head = GetNodeOrNull<Camera3D>("PlayerHead");
		
		if(head == null){
			GD.PushError("FATAL ERROR: PlayerHead does not exist in the scene!");
			GetTree().Quit(1);
			return;
		}
		
		head.Current = IsMultiplayerAuthority();
		head.Rotation = new Vector3(0, 0, 0);

		playerSoundPlayer = GetNodeOrNull<AudioStreamPlayer>("PSP");
		
		if(playerSoundPlayer == null){
			GD.PushError("FATAL ERROR: Player Sound Player does not exist in the scene!");
			GetTree().Quit(1);
			return;
		}

		if(playerSteps == null){
			GD.PushError("FATAL ERROR: playerSteps does not have sound!");
			GetTree().Quit(1);
			return;
		}

		playerSoundPlayer.Stream = playerSteps;
		playerSoundPlayer.VolumeDb = 10;
		playerSoundPlayer.Stop();

		playerNameLabel = GetNode<Label3D>("PlayerName");
		if(playerNameLabel == null)
		{
			GD.PushError("FATAL ERROR: playerNameLabel does not exist!");
			GetTree().Quit(1);
			return;
		}
		
		playerNameLabel.Visible = !IsMultiplayerAuthority();
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
	
	public override void _PhysicsProcess(double delta){
		if (!IsMultiplayerAuthority())
		{
			UpdateSteps();
			return;
		}
		
		Vector3 velocity = Velocity;

		if(!IsOnFloor()){
			velocity.Y += gravity * (float) delta;
		}

		if (Input.IsActionJustPressed("jump") && IsOnFloor())
		{
			velocity.Y = jumpForce;
		}

		float x_axis = Input.GetAxis("left", "right");
		float z_axis = Input.GetAxis("front", "back");
		
		Vector3 dir = (Transform.Basis * new Vector3(x_axis, 0, z_axis)).Normalized();

		if(dir != Vector3.Zero){
			velocity.X = dir.X * playerVelocity;
			velocity.Z = dir.Z * playerVelocity;
		}else{
			velocity.X = Mathf.MoveToward(velocity.X, 0, desaceleration);
			velocity.Z = Mathf.MoveToward(velocity.Z, 0, desaceleration);
		}


		Velocity = velocity;
		MoveAndSlide();

		walking = IsOnFloor() && GetRealVelocity().Length() > 0.1f;
		UpdateSteps();

		// BODY MOVIMENTATION IN Y
		Quaternion currentBodyQuaternion = Transform.Basis.GetRotationQuaternion();
		Quaternion targetBodyQuaternion = new Quaternion(Vector3.Up, horizontalInput);
		Quaternion smoothQuaternion = currentBodyQuaternion.Slerp(targetBodyQuaternion, (float) (delta * smoothSpeed)).Normalized();
		Transform = new Transform3D(new Basis(smoothQuaternion), Transform.Origin);
		
		// CAMERA MOVIMENTATION IN X
		Quaternion currentHeadQuaternion = head.Transform.Basis.GetRotationQuaternion();
		Quaternion targetHeadQuaternion = new Quaternion(Vector3.Right, verticalInput);
		Quaternion smoothHeadQuaternion = currentHeadQuaternion.Slerp(targetHeadQuaternion, (float) (delta * smoothSpeed)).Normalized();
		head.Transform = new Transform3D(new Basis(smoothHeadQuaternion), head.Transform.Origin);
	}
	
	public override void _Input(InputEvent @event)
	{
		if (!IsMultiplayerAuthority()) return;
		
		// SAVE CAMERA MOTIONd
		if(@event is InputEventMouseMotion mouseMotion){
			horizontalInput -= mouseMotion.Relative.X * mouseSens;
			verticalInput -= mouseMotion.Relative.Y * mouseSens;

			//Clamp in -85 and 85 the vertical, to camera not flip.
			verticalInput = Mathf.Clamp(verticalInput, Mathf.DegToRad(-65f), Mathf.DegToRad(65f));
		}
	}

	public void SetNameVisible(Boolean p_visible)
	{
		playerNameLabel.Visible = p_visible;
	}

	private void UpdateSteps()
	{
		if (walking && !playerSoundPlayer.Playing) playerSoundPlayer.Play();
		else if (!walking) playerSoundPlayer.Stop();
	}

	public void TakeDamage(int damage)
	{
		if (!Multiplayer.IsServer()) return;
		playerLife = Mathf.Max(playerLife - damage, 0);
	}
}
