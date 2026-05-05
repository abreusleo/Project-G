public sealed class CellGrowth : Component
{
	// 1 / sphere_model_native_radius
	// models/dev/sphere.vmdl native radius ≈ 10u → ScaleFactor = 0.1
	[Property] public float ScaleFactor { get; set; } = 0.1f;

	[Sync] public float Mass { get; set; } = 50f;

	public float Radius => MathF.Sqrt( Mass / MathF.PI );

	protected override void OnStart()
	{
		ApplyScale();
	}

	public void AddMass( float amount )
	{
		Mass += amount;
		ApplyScale();
	}

	void ApplyScale()
	{
		float r = Radius * ScaleFactor;
		Transform.LocalScale = new Vector3( r, r, r );
	}
}
