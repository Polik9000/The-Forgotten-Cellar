namespace TFC.Game
{
    /// <summary>Krysa (Pack): honí hráče a kousne při kontaktu.</summary>
    public class RatAI : EnemyBrain
    {
        public override void Tick(float dt) => Body.Chase(dt, Body.Definition.Speed);
    }
}
