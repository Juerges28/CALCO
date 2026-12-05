using System.Collections.Generic;
using UnityEngine;

// El puesto del contrabandista del campamento: bobinas baratas y productos potentes que corrompen. Lo comprado se
// gasta en la proxima bajada.
public class SmuggledDef
{
    public string id;
    public string name;
    public string icon;
    public string chips;      // ver ChoiceEffect.Parse
    public int price;
    public int coils;         // bobinas extra
    public float corruption;
    public bool revealRoutes;
    public PerkDef perk;
}

public static class Smuggler
{
    public static readonly SmuggledDef[] All =
    {
        new SmuggledDef { id = "coils", name = "BOBINAS", icon = "rock", price = 3, coils = 3, chips = "+rock:+3" },
        new SmuggledDef
        {
            id = "blackoil", name = "ACEITE NEGRO", icon = "bolt", price = 12, corruption = 25f, chips = "+walk:+25 %;-corrupt:25 %",
            perk = new PerkDef { id = "blackoil", name = "ACEITE NEGRO", icon = "bolt", speedFactor = 1.25f }
        },
        new SmuggledDef
        {
            id = "livinglens", name = "LENTE VIVA", icon = "lantern", price = 20, corruption = 35f,
            chips = "+lantern:+4 M;+sonar:+4 M;-corrupt:35 %",
            perk = new PerkDef { id = "livinglens", name = "LENTE VIVA", icon = "lantern", lanternAdd = 4f, sonarRadiusAdd = 4f }
        },
        new SmuggledDef
        {
            id = "motorcore", name = "NÚCLEO DEL MOTOR", icon = "crystal", price = 25, corruption = 45f, revealRoutes = true,
            chips = "+skull:RUTAS;-corrupt:45 %"
        }
    };

    public static SmuggledDef ById(string id)
    {
        foreach (SmuggledDef def in All)
        {
            if (def.id == id) return def;
        }

        return null;
    }

    public static void Open(System.Action<string> toast)
    {
        List<ChoiceEntry> entries = new List<ChoiceEntry>();
        foreach (SmuggledDef def in All)
        {
            bool owned = def.coils == 0 && GameState.Contraband == def.id;
            entries.Add(new ChoiceEntry
            {
                icon = def.icon,
                title = def.name,
                effects = ChoiceEffect.Parse(def.chips),
                footer = owned ? "YA LO LLEVAS" : def.price + " PINES"
            });
        }

        ChoicePanel.Show("EL CONTRABANDISTA", "TIENES " + GameState.Money + " PINES  ·  SE GASTA EN LA PRÓXIMA BAJADA",
            new Color(0.82f, 0.6f, 1f), entries, chosen =>
            {
                if (chosen < 0) return;
                Buy(All[chosen], toast);
            }, true);
    }

    static void Buy(SmuggledDef def, System.Action<string> toast)
    {
        if (def.coils == 0 && GameState.Contraband == def.id)
        {
            toast?.Invoke("YA LLEVAS ESE");
            return;
        }

        if (def.coils > 0 && GameState.ExtraCoils >= 6)
        {
            toast?.Invoke("NO TE CABEN MÁS BOBINAS");
            return;
        }

        if (!GameState.TrySpend(def.price))
        {
            toast?.Invoke("FALTAN PINES");
            return;
        }

        // Solo cabe un producto corrupto a la vez: el nuevo sustituye al anterior.
        if (def.coils > 0) GameState.AddExtraCoils(def.coils);
        else GameState.SetContraband(def.id);

        Sfx.Play(Sfx.Pickup);
        toast?.Invoke(def.name + " EN LA MOCHILA");
    }
}
