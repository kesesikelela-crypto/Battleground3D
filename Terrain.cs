using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Battleground3D;

public class Terrain
{
    private VertexBuffer vertexBuffer;
    private IndexBuffer indexBuffer;
    private int primitiveCount;
    private BasicEffect effect;

    private float[,] heights;
    private int width;
    private int height;
    private float mapScale; // Stores how stretched the map is

    public void LoadHeightmap(GraphicsDevice graphicsDevice, Texture2D heightMap, float heightScale, float mapScale)
    {
        this.mapScale = mapScale;
        width = heightMap.Width;
        height = heightMap.Height;

        heights = new float[width, height];
        Color[] heightMapData = new Color[width * height];
        heightMap.GetData(heightMapData);

        VertexPositionColor[] vertices = new VertexPositionColor[width * height];

        for (int z = 0; z < height; z++)
        {
            for (int x = 0; x < width; x++)
            {
                float normalizedHeight = heightMapData[x + z * width].R / 255f;
                float y = normalizedHeight * heightScale;
                
                heights[x, z] = y; 

                Color color = Color.Lerp(Color.DarkGreen, Color.SaddleBrown, normalizedHeight);
                
                // Multiply X and Z by the mapScale to stretch the grid
                Vector3 position = new Vector3((x - (width / 2f)) * mapScale, y, (z - (height / 2f)) * mapScale);
                vertices[x + z * width] = new VertexPositionColor(position, color);
            }
        }

        int numTriangles = (width - 1) * (height - 1) * 2;
        primitiveCount = numTriangles;
        short[] indices = new short[numTriangles * 3];

        int counter = 0;
        for (int z = 0; z < height - 1; z++)
        {
            for (int x = 0; x < width - 1; x++)
            {
                short topLeft = (short)(x + z * width);
                short topRight = (short)((x + 1) + z * width);
                short bottomLeft = (short)(x + (z + 1) * width);
                short bottomRight = (short)((x + 1) + (z + 1) * width);

                indices[counter++] = topLeft;
                indices[counter++] = topRight;
                indices[counter++] = bottomLeft;

                indices[counter++] = bottomLeft;
                indices[counter++] = topRight;
                indices[counter++] = bottomRight;
            }
        }

        vertexBuffer = new VertexBuffer(graphicsDevice, typeof(VertexPositionColor), vertices.Length, BufferUsage.WriteOnly);
        vertexBuffer.SetData(vertices);

        indexBuffer = new IndexBuffer(graphicsDevice, IndexElementSize.SixteenBits, indices.Length, BufferUsage.WriteOnly);
        indexBuffer.SetData(indices);

        effect = new BasicEffect(graphicsDevice)
        {
            VertexColorEnabled = true,
            LightingEnabled = false,
            FogEnabled = true,
            FogColor = Color.SkyBlue.ToVector3(),
            FogStart = 200f, // Pushed back to match bigger map
            FogEnd = 800f    // Pushed back to match bigger map
        };
    }

    public float GetHeightAt(float x, float z)
    {
        // Divide by mapScale to convert physical coordinates back to the array grid
        float mapX = (x / mapScale) + (width / 2f);
        float mapZ = (z / mapScale) + (height / 2f);

        int col = (int)mapX;
        int row = (int)mapZ;

        if (col < 0) col = 0;
        if (col >= width - 1) col = width - 2;
        if (row < 0) row = 0;
        if (row >= height - 1) row = height - 2;

        float tx = mapX - col;
        float tz = mapZ - row;

        float h0 = MathHelper.Lerp(heights[col, row], heights[col + 1, row], tx);
        float h1 = MathHelper.Lerp(heights[col, row + 1], heights[col + 1, row + 1], tx);
        
        return MathHelper.Lerp(h0, h1, tz);
    }

    public void Draw(GraphicsDevice graphicsDevice, Matrix view, Matrix projection)
    {
        effect.World = Matrix.Identity;
        effect.View = view;
        effect.Projection = projection;

        graphicsDevice.SetVertexBuffer(vertexBuffer);
        graphicsDevice.Indices = indexBuffer;

        foreach (EffectPass pass in effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            graphicsDevice.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, primitiveCount);
        }
    }
}