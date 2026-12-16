// ============================================================================
// Tienda - Reglas de compra (C# puro, sin interfaz: fácil de probar).
// Une la ECONOMÍA (monedas) con la EXPERIENCIA (nivel del jugador):
//   - Personaje con nivel mínimo mayor al del jugador -> bloqueado ("Requiere nivel 6").
//   - Nivel suficiente pero faltan monedas            -> "Te faltan 40 monedas".
//   - Nivel y monedas suficientes                     -> se puede comprar.
//   - Comprado                                        -> se puede usar (equipar).
// Gastar monedas y equipar se guardan en el almacén de progreso (RF15).
// ============================================================================
using WordRunner.Core;
using WordRunner.Progression;

namespace WordRunner.Characters
{
    public enum ShopState { Equipped, Owned, CanBuy, NeedCoins, NeedLevel }

    public static class CharacterShop
    {
        public static ShopState StateOf(CharacterDefinition def, int playerLevel, int coins, CharacterSaveData save)
        {
            save = (save ?? new CharacterSaveData()).Sanitize();
            if (def == null) return ShopState.NeedLevel;
            if (save.selected == def.id) return ShopState.Equipped;
            if (save.owned.Contains(def.id) || def.IsFree) return ShopState.Owned;
            if (playerLevel < def.requiredLevel) return ShopState.NeedLevel;
            if (coins < def.price) return ShopState.NeedCoins;
            return ShopState.CanBuy;
        }

        public static ShopState StateOf(CharacterDefinition def, IProgressStore store)
        {
            var p = store.LoadPlayer();
            return StateOf(def, p.level, p.coins, store.LoadCharacters());
        }

        /// <summary>Compra (si se puede) y equipa el personaje. Devuelve false con el motivo si no.</summary>
        public static bool TryBuy(CharacterDefinition def, IProgressStore store, out string reason)
        {
            reason = null;
            var player = store.LoadPlayer();
            var save = store.LoadCharacters().Sanitize();
            switch (StateOf(def, player.level, player.coins, save))
            {
                case ShopState.NeedLevel: reason = $"Necesitas nivel {def.requiredLevel}"; return false;
                case ShopState.NeedCoins: reason = $"Te faltan {def.price - player.coins} monedas"; return false;
                case ShopState.Equipped:
                case ShopState.Owned: return Equip(def, store);
            }

            // Monedas: si hay una partida en curso, a través del ProgressionManager (su copia en memoria).
            if (ProgressionManager.Instance != null)
            {
                if (!ProgressionManager.Instance.TrySpendCoins(def.price)) { reason = "No tienes monedas suficientes"; return false; }
            }
            else
            {
                player.coins -= def.price;
                store.SavePlayer(player);
                GameEvents.RaiseCoinsChanged(player.coins);
            }
            save.owned.Add(def.id);
            save.selected = def.id;
            store.SaveCharacters(save);
            store.Flush();
            GameEvents.RaiseCharacterChanged(def.id);
            return true;
        }

        /// <summary>Usa un personaje ya comprado.</summary>
        public static bool Equip(CharacterDefinition def, IProgressStore store)
        {
            var save = store.LoadCharacters().Sanitize();
            if (def == null || (!save.owned.Contains(def.id) && !def.IsFree)) return false;
            if (!save.owned.Contains(def.id)) save.owned.Add(def.id);
            save.selected = def.id;
            store.SaveCharacters(save);
            store.Flush();
            GameEvents.RaiseCharacterChanged(def.id);
            return true;
        }

        public static string SelectedId(IProgressStore store) => store.LoadCharacters().Sanitize().selected;
    }
}
