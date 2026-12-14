using Godot;
using System;

public partial class Bullet : Node3D
{
	private RayCast3D rayCastCollision;
	private Area3D area3d;
	
	private float bulletVelocity = 5.0f;
	private Vector3 BulletDir { get; set; }
	
	//34 to kill in 3 hits
	private int dmg = 34;
	
	public override void _Ready(){
		rayCastCollision = GetNodeOrNull<RayCast3D>("RayCast3D");
		if(rayCastCollision == null){
			GD.PushError("FATAL ERROS: RayCast3D does not exist!");
			GetTree().Quit(1);
			return;
		}
		
		area3d = GetNodeOrNull<Area3D>("Area3D");
		if(area3d == null){
			GD.PushError("FATAL ERROR: area3d does not exist");
			GetTree().Quit(1);
			return;
		}
		
		area3d.BodyEntered += OnBodyEntered;
		GD.Print($"[peer {Multiplayer.GetUniqueId()}] bala criada");
	}

	public override void _PhysicsProcess(double delta){
		if(rayCastCollision.IsColliding()){
			var collider = rayCastCollision.GetCollider();
			if(collider is Node node){
				if(node.IsInGroup("Player")){
					var player = (Player) collider;
					if(player.IsMultiplayerAuthority()) return;
					player.TakeDamage(dmg);
					player.RpcId(1, Player.MethodName.RequestDamage, dmg);
					QueueFree();
				}
			}else{
				QueueFree();
			}
		}
		
		GlobalPosition += BulletDir * bulletVelocity * (float) delta;
	}
	
	private void OnBodyEntered(Node3D body){
		GD.Print($"[peer {Multiplayer.GetUniqueId()}] bala bateu em {body.Name} ({body.GetType().Name})");
		if(body.IsInGroup("Player")){
			GD.Print($"[peer {Multiplayer.GetUniqueId()}] bala bateu em {body.Name} ({body.GetType().Name})");
			var player = (Player) body;
			if(player.IsMultiplayerAuthority()) return;
			player.TakeDamage(dmg);
			player.RpcId(1, Player.MethodName.RequestDamage, dmg);
			QueueFree();
		}
		
		QueueFree();
	}
	
	public void SetBulletDir(Vector3 bulletDir_){
		BulletDir = bulletDir_;
	}
}
