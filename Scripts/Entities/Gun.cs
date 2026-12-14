using Godot;
using System;

public partial class Gun : Node
{

	private const int TIMER_TO_SHOOT = 2;

	[Export]
	private Boolean can_shoot = true;

	private MeshInstance3D muzzle;
	private PackedScene bulletScene = GD.Load<PackedScene>("res://Scenes/Entities/bullet.tscn");
	private Bullet bullet;
	private Timer timer;

	
	public override void _Ready(){
		muzzle = GetNodeOrNull<MeshInstance3D>("RootNode/PistolArmature/Skeleton3D/Muzzle");
		if(muzzle == null){
			GD.PushError("FATAL ERROR: muzzle does not exist!");
			GetTree().Quit(1);
			return;
		}

		timer = new Timer();
		timer.WaitTime = 2;
		timer.OneShot = true;
		timer.Autostart = true;
		timer.Timeout += OnTimerTimout;
	}
	
	public void Shoot(Vector2 aimPosition, Camera3D camera)
	{
		if(!can_shoot) return;

		can_shoot = false;

		var center = camera.GetViewport().GetVisibleRect().Size / 2.0f;
		var from = camera.ProjectRayOrigin(center);
		var to = from + camera.ProjectRayNormal(center) * 1000.0f;

		var query = PhysicsRayQueryParameters3D.Create(from, to);
		Node node = GetParent();

		while (node != null && node is not CharacterBody3D)
			node = node.GetParent();

		if (node is CharacterBody3D player)
			query.Exclude = new Godot.Collections.Array<Rid> { player.GetRid() };

		var hit = camera.GetWorld3D().DirectSpaceState.IntersectRay(query);

		var targetPos = hit.Count > 0 ? (Vector3)hit["position"] : to;

		bullet = bulletScene.Instantiate<Bullet>();
		GetTree().CurrentScene.AddChild(bullet);
		bullet.GlobalPosition = muzzle.GlobalPosition;

		var dir = (targetPos - muzzle.GlobalPosition).Normalized();
		bullet.LookAt(targetPos);
		bullet.SetBulletDir(dir);
	}

	private void OnTimerTimout()
	{
		can_shoot = !can_shoot;
	}
}
