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


	// Player infos ( gun, inventory etc... ) ------------------------------------
	private String playerName { get; set; }

	private int playerId { get; set; }

	[Export]
	private int playerLife { get; set; }

	[Export]
	private int NetworkId { get; set; }

	private PlayerProfession playerProfession;

	private PlayerType playerType;
	
	private Gun gun;

	//Variables that is replicate by the server
	[Export] private Vector3 netPosition;
	[Export] private float netRotationY;
	[Export] private bool walking;

 
	// Player Nodes
	private Camera3D head;
	private Label3D playerNameLabel;
	private MultiplayerSynchronizer walkSync;
	private MultiplayerSynchronizer statsSync;

	//Player input
	private float horizontalInput = 0.0f;
	private float verticalInput = 0.0f;
	

	// Others
	private AudioStreamPlayer playerSoundPlayer;
	
	public override void _Ready()
	{
		if (IsMultiplayerAuthority()) Input.MouseMode = Input.MouseModeEnum.Captured;
	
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
		
		gun = GetNodeOrNull<Gun>("PlayerHead/Mao/RootScene");
		if(gun == null){
			GD.PushError("FATAL ERROR: gun does not exist!");
			GetTree().Quit(1);
			return;
		}
		
		walkSync = new MultiplayerSynchronizer { Name = "walkSync" };
		statsSync = new MultiplayerSynchronizer { Name = "statsSync" };

		ConfigSyncs();
	
		AddChild(walkSync);
		AddChild(statsSync);
		
		walkSync.SetMultiplayerAuthority(GetMultiplayerAuthority());
		statsSync.SetMultiplayerAuthority(1);    

		playerNameLabel.Visible = !IsMultiplayerAuthority();

		netPosition = Position;
		netRotationY = Rotation.Y;
	}

	public void ConfigSyncs(){
		var configWalk = new SceneReplicationConfig();
		var configStats = new SceneReplicationConfig();

		var propWalk = new NodePath(".:walking");
		configWalk.AddProperty(propWalk);
		configWalk.PropertySetReplicationMode(propWalk, SceneReplicationConfig.ReplicationMode.Always);
		configWalk.PropertySetSpawn(propWalk, true);

		var netPositionProp = new NodePath(".:netPosition");
		configWalk.AddProperty(netPositionProp);
		configWalk.PropertySetReplicationMode(netPositionProp, SceneReplicationConfig.ReplicationMode.Always);
		configWalk.PropertySetSpawn(netPositionProp, true);

		var netRotationYProp = new NodePath(".:netRotationY");
		configWalk.AddProperty(netRotationYProp);
		configWalk.PropertySetReplicationMode(netRotationYProp, SceneReplicationConfig.ReplicationMode.Always);
		configWalk.PropertySetSpawn(netRotationYProp, true);

		var playerLifeProp = new NodePath(".:playerLife");
		configStats.AddProperty(playerLifeProp);
		configStats.PropertySetReplicationMode(playerLifeProp, SceneReplicationConfig.ReplicationMode.Always);
		configStats.PropertySetSpawn(playerLifeProp, true);

		walkSync.ReplicationConfig = configWalk;
		statsSync.ReplicationConfig = configStats;
					
	}

	public override void _PhysicsProcess(double delta){
		if (!IsMultiplayerAuthority())
		{
			FollowOwner((float)delta);
			UpdateEffects();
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
		UpdateEffects();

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

		netPosition = Position;
		netRotationY = Rotation.Y;
	}
	
	private void FollowOwner(float delta)
	{
		float t = Mathf.Min(1f, 15f * delta);
		Position = Position.Lerp(netPosition, t);

		Vector3 rot = Rotation;
		rot.Y = Mathf.LerpAngle(rot.Y, netRotationY, t);
		Rotation = rot;
	}

	//add player animation here
	private void UpdateEffects()
	{
		if (walking && !playerSoundPlayer.Playing) playerSoundPlayer.Play();
		else if (!walking) playerSoundPlayer.Stop();
	}

	public override void _Input(InputEvent @event)
	{
		if (!IsMultiplayerAuthority()) return;
		
		if(@event is InputEventMouseButton mouseEventClick){
			if(mouseEventClick.ButtonIndex == MouseButton.Left && mouseEventClick.Pressed){
				gun.Shoot();
			}
		}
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

	public void TakeDamage(int damage)
	{
		if (!Multiplayer.IsServer()) return;
		playerLife = Mathf.Max(playerLife - damage, 0);
	}
}
