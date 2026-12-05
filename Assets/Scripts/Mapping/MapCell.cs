using UnityEngine;

public class MapCell : MonoBehaviour
{
    int x;
    int y;

    public void SetGridPos(int a, int b)
    {
        x = a;
        y = b;
    }
}