public sealed class FoodSpawner : Component
{
	[Property] public int MaxFood { get; set; } = 200;
	[Property] public Vector2 MapHalfExtents { get; set; } = new Vector2( 500f, 500f );
	[Property] public Color FoodColor { get; set; } = new Color( 0.2f, 0.9f, 0.3f );

	static readonly Model SphereModel = Model.Load( "models/dev/sphere.vmdl" );

	int _liveCount;

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;
		while ( _liveCount < MaxFood )
			SpawnOne();
	}

	void SpawnOne()
	{
		var go = new GameObject( true, "Food" );
		go.Transform.Position = RandomPosition();
		go.Transform.LocalScale = Vector3.One * 0.15f;
		go.SetParent( GameObject, false );

		var renderer = go.AddComponent<ModelRenderer>();
		renderer.Model = SphereModel;
		renderer.Tint = FoodColor;

		var pickup = go.AddComponent<FoodPickup>();
		pickup.Spawner = this;

		_liveCount++;
	}

	public void OnFoodConsumed() => _liveCount--;

	Vector3 RandomPosition()
	{
		float x = ( Random.Shared.NextSingle() * 2f - 1f ) * MapHalfExtents.x;
		float y = ( Random.Shared.NextSingle() * 2f - 1f ) * MapHalfExtents.y;
		return new Vector3( x, y, 5f );
	}
}
