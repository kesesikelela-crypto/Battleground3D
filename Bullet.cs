using Microsoft.Xna.Framework;

namespace Battleground3D;

public class Bullet
{
    public Vector3 Position;
    public Vector3 Velocity;
    public float LifeTime; // How many seconds before it despawns
    public bool IsEnemy;   // Did you shoot it, or did the AI?
    
    // The physical 3D hitbox of the bullet
    public BoundingSphere Hitbox => new BoundingSphere(Position, 1.5f);
}