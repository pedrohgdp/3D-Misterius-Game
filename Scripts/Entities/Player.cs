using Godot;
using PlayerTypes;
using System;
using System.Collections.Generic;

public partial class Player : CharacterBody3D
{
	[Signal]
	public delegate void OnPlayerDieEventHandler();

	//SOUNDS 
	[Export]
	private AudioStream playerSteps;
	[Export]
	private AudioStream gunSound;
	
	// ---------

	// Player Configs -----------------------------
	[Export]
	private float playerVelocity = 15.0f;
	[Export]
	private float gravity = -50.0f;
	[Export]
	private float jumpForce = 20.0f;
	[Export]
	private float desaceleration = 15.0f;
	[Export]
	private float mouseSens = 0.001f;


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
	private AudioStreamPlayer gunPlayer;

	private Label aim;
	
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

		gunPlayer = new AudioStreamPlayer();
		AddChild(gunPlayer);
		gunPlayer.Stream = gunSound;
		gunPlayer.VolumeDb = -15;
		gunPlayer.Stop();
		gunPlayer.Finished += OnGunShootFinished;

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

		// AIM ---------------------
		CanvasLayer canvas = new CanvasLayer();

		aim = new Label();
		aim.Text = ".";
		aim.AddThemeFontSizeOverride("font_size", 20);
		aim.AddThemeColorOverride("font_color", new Color(1, 1, 1, 0.5f));
		aim.HorizontalAlignment = HorizontalAlignment.Center;
		aim.VerticalAlignment = VerticalAlignment.Center;
		aim.MouseFilter = Control.MouseFilterEnum.Ignore;

		aim.SetAnchorsPreset(Control.LayoutPreset.Center);
		aim.GrowHorizontal = Control.GrowDirection.Both;
		aim.GrowVertical = Control.GrowDirection.Both;

		canvas.AddChild(aim);
		AddChild(canvas);
		canvas.Visible = IsMultiplayerAuthority();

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
				if (!gunPlayer.Playing)
				{
					gunPlayer.Play();
				}
				gun.Shoot(aim.Position, head);
			}
		}
		// SAVE CAMERA MOTIONd
		if(@event is InputEventMouseMotion mouseMotion){
			horizontalInput -= mouseMotion.Relative.X * mouseSens;
			verticalInput -= mouseMotion.Relative.Y * mouseSens;
			verticalInput = Mathf.Clamp(verticalInput, Mathf.DegToRad(-65f), Mathf.DegToRad(65f));

			Rotation = new Vector3(0, horizontalInput, 0);
			head.Rotation = new Vector3(verticalInput, 0, 0);
		}
	}

	public void OnGunShootFinished()
	{
		if (!gunPlayer.Playing)
		{
			return;
		}
		gunPlayer.Stop();
	}

	public void SetNameVisible(Boolean p_visible)
	{
		playerNameLabel.Visible = p_visible;
	}

	public void TakeDamage(int damage)
	{
		if (!Multiplayer.IsServer()) return;
		playerLife = Mathf.Max(playerLife - damage, 0);
		GD.Print("Player: ", NetworkId, "Life: ", playerLife);
		if(playerLife == 0)
		{
			
		}
	}

	public Boolean SetFirstPlayerType(bool hasAssasin)
	{
		if (hasAssasin)
		{
			playerType = PlayerType.DECTETIVE;
			return true;
		}

		Random random = new Random();
		int choice = random.Next(1, 2);

		switch (choice){
			case 1:
				playerType = PlayerType.DECTETIVE;
				return false;
			case 2:
				playerType = PlayerType.ASSASIN;
				return true;
			default:
				return false;
		}
	}

	public static void SetFirstPlayerProfession(Dictionary<int, Player> players)
	{
		var professions = new List<PlayerProfession>
		{
			PlayerProfession.ComputerScientist,
			PlayerProfession.Healer,
			PlayerProfession.Shooter
		};

		var rng = new RandomNumberGenerator();
		rng.Randomize();

		for (int i = professions.Count - 1; i > 0; i--)
		{
			int j = rng.RandiRange(0, i);

			(professions[i], professions[j]) =
				(professions[j], professions[i]);
		}

		int index = 0;

		foreach (Player player in players.Values)
		{
			player.playerProfession = professions[index];
			index++;
		}
	}

	public void setPlayerProfession(PlayerProfession profession)
	{
		playerProfession = profession;
	}

	public void setPlayerTypes(PlayerType type)
	{
		playerType = type;
	}

	public PlayerProfession getPlayerProfession()
	{
		return playerProfession;
	}

	public PlayerType getPlayerType()
	{
		return playerType;
	}

	public void setNetworkId(int networkId)
	{
		NetworkId = networkId;
	}
}
