public sealed class TopDownCamera : Component
{
	[Property] public float Height { get; set; } = 800f;

	GameObject _player;

	protected override void OnStart()
	{
		_player = Scene.GetAllObjects( true ).FirstOrDefault( o => o.Tags.Has( "player" ) );
	}

	protected override void OnUpdate()
	{
		if ( _player.IsValid() )
			Transform.Position = _player.Transform.Position.WithZ( Height );

		// Programmatic top-down: look straight down, +Y as screen-up
		Transform.Rotation = Rotation.LookAt( Vector3.Down, Vector3.Forward );
	}
}
