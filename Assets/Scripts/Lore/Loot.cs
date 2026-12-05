using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Botin de la cueva: pines de oro (se suman solos) y placas de silicio (valen mucho, pesan mucho).
public class LootPickup : MonoBehaviour
{
    public bool IsPlate { get; private set; }

    public static readonly List<LootPickup> All = new List<LootPickup>();

    static bool plateExplained;
    static float nextFullWarning;

    // Una placa recien soltada no se vuelve a recoger hasta que Tika se aparte.
    bool armed = true;

    public static LootPickup Create(bool plate, Vector3 position, Transform parent, bool armed = true)
    {
        GameObject go = new GameObject(plate ? "SiliconPlate" : "GoldPin");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(position.x, 0f, position.z);

        SphereCollider trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = plate ? 1.1f : 0.9f;
        trigger.center = Vector3.up * 0.5f;

        LootPickup loot = go.AddComponent<LootPickup>();
        loot.IsPlate = plate;
        loot.armed = armed;

        GameObject art = new GameObject("Art");
        art.transform.SetParent(go.transform, false);
        art.transform.localPosition = Vector3.up * 0.55f;

        Sprite sprite = ItemIcons.Get(plate ? "plate" : "coin");
        art.transform.localScale = Vector3.one * ((plate ? 1.1f : 0.65f) / sprite.bounds.size.y);

        SpriteRenderer sr = art.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 2;
        art.AddComponent<Billboard>();
        art.AddComponent<Bobbing>().amplitude = 0.1f;

        GameObject halo = new GameObject("Halo");
        halo.transform.SetParent(go.transform, false);
        halo.transform.localPosition = Vector3.up * 0.55f;
        halo.transform.localScale = Vector3.one * (plate ? 2.6f : 1.8f);
        SpriteRenderer glow = halo.AddComponent<SpriteRenderer>();
        glow.sprite = PixelSprites.Glow();
        glow.color = plate ? new Color(0.35f, 0.75f, 1f, 0.4f) : new Color(1f, 0.8f, 0.3f, 0.4f);
        halo.AddComponent<Billboard>();

        return loot;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void OnTriggerEnter(Collider other)
    {
        if (!armed || !other.CompareTag("Player")) return;

        if (!IsPlate)
        {
            Backpack.AddGold(Backpack.GoldPickupValue);
            Sfx.Play(Sfx.Pickup, 0.6f);
            Destroy(gameObject);
            return;
        }

        if (!Backpack.TryAddPlate())
        {
            if (Time.time >= nextFullWarning)
            {
                nextFullWarning = Time.time + 4f;
                ToolsHud.Toast("NO CABE LA PLACA: LANZA BOBINAS PARA HACER SITIO");
            }

            return;
        }

        if (!plateExplained)
        {
            plateExplained = true;
            ToolsHud.Toast("PLACA DE SILICIO: VALE " + Backpack.PlateValue + " PINES, PERO PESA   [X] SOLTAR");
        }

        Sfx.Play(Sfx.Pickup);
        Destroy(gameObject);
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) armed = true;
    }
}

// Tecla X: soltar una placa para volver a correr. Cae con estruendo, asi que tambien puede servir de distraccion.
public class LootDrop : MonoBehaviour
{
    void Update()
    {
        Keyboard k = Keyboard.current;
        if (k == null || !k.xKey.wasPressedThisFrame || Time.timeScale == 0f || UIManager.uiOpen) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || !Backpack.TryDropPlate()) return;

        Vector3 position = player.transform.position;
        LootPickup.Create(true, position, transform, false);

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null) NoiseEmitter.Emit(position, 4f, 7f, movement.enemyMask);
        Sfx.Play(Sfx.Rumble, 0.5f);
    }
}
