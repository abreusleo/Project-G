public sealed class CellMovement : Component
{
	const float BaseSpeed = 200f;

	CellGrowth _growth;
	Rigidbody _rb;

	public float Speed => BaseSpeed / MathF.Sqrt( MathF.Max( _growth.Mass, 1f ) );

	protected override void OnStart()
	{
		_growth = Components.Get<CellGrowth>();
		_rb = Components.Get<Rigidbody>();
	}

	protected override void OnUpdate()
	{
		if ( IsProxy ) return;

		var move = Input.AnalogMove;
		var dir = new Vector3( move.x, move.y, 0f );

		if ( !dir.IsNearlyZero() )
			_rb.Velocity = dir.Normal * Speed;
	}
}
