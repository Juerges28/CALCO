using UnityEngine;

public class PerlinNoise : MonoBehaviour
{
    public int width = 256;
    public int height = 256;

    public float scale = 20f;
    public float offsetX = 100f;
    public float offsetY = 100f;
    public bool round;

    // void Start()
    // {
    //     offsetX = Random.Range(0f, 999999f);
    //     offsetY = Random.Range(0f, 999999f);
    // }

    void Update()
    {
        Renderer renderer = GetComponent<Renderer>();
        renderer.material.mainTexture = GenerateTexture();
    }

    Texture2D GenerateTexture()
    {
        Texture2D texture = new Texture2D(width, height);

        for(int x = 0; x < width; x++)
        {
            for(int y = 0; y < height; y++)
            {
                Color color = CalculateColor(x, y);
                texture.SetPixel(x,y, color);
            }
        }

        texture.Apply();
        return texture;
    }

    Color CalculateColor(float x, float y)
    {
        float xCoord = x / width * scale + offsetX;
        float yCoord = y/ height * scale + offsetY;

        float sample = Mathf.PerlinNoise(xCoord, yCoord);
        if(round) sample = Mathf.RoundToInt(sample);
        return new Color(sample, sample, sample);
    }
}
