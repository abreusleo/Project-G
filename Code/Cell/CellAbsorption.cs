public sealed class CellAbsorption : Component
{
	const float AbsorptionThreshold = 1.15f;

	CellGrowth _growth;

	protected override void OnStart()
	{
		_growth = Components.Get<CellGrowth>();
	}

	protected override void OnFixedUpdate()
	{
		if ( IsProxy || !_growth.IsValid() ) return;

		var selfPos = Transform.Position;
		var selfRadius = _growth.Radius;

		foreach ( var other in Scene.GetAllComponents<CellGrowth>().ToList() )
		{
			if ( other.GameObject == GameObject ) continue;
			if ( !other.IsValid() ) continue;

			float dist = (selfPos - other.Transform.Position).WithZ( 0 ).Length;
			if ( dist >= selfRadius + other.Radius ) continue;
			if ( selfRadius <= other.Radius * AbsorptionThreshold ) continue;

			_growth.AddMass( other.Mass );
			other.GameObject.Destroy();
		}

		foreach ( var food in Scene.GetAllComponents<FoodPickup>().ToList() )
		{
			if ( !food.IsValid() ) continue;
			if ( (selfPos - food.Transform.Position).WithZ( 0 ).Length >= selfRadius ) continue;

			_growth.AddMass( 1f );
			food.Spawner?.OnFoodConsumed();
			food.GameObject.Destroy();
		}
	}
}
