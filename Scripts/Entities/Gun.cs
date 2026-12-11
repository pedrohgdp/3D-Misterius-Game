using Godot;
using System;

public partial class Gun : Node
{
	private MeshInstance3D muzzle;
	private PackedScene bulletScene = GD.Load<PackedScene>("res://Scenes/Entities/bullet.tscn");
	private Bullet bullet;
	
	public override void _Ready(){
		muzzle = GetNodeOrNull<MeshInstance3D>("RootNode/PistolArmature/Skeleton3D/Muzzle");
		if(muzzle == null){
			GD.PushError("FATAL ERROR: muzzle does not exist!");
			GetTree().Quit(1);
			return;
		}
	}
	
	public void Shoot(){
		bullet = bulletScene.Instantiate<Bullet>();
		GetTree().CurrentScene.AddChild(bullet);
		
		bullet.GlobalPosition = muzzle.GlobalPosition;
		bullet.Rotation = muzzle.GlobalRotation;
		bullet.SetBulletDir(muzzle.GlobalTransform.Basis.Z.Normalized());
	}
}
