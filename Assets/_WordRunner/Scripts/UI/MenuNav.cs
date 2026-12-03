// ============================================================================
// RF14 - Navegación explícita entre elementos (en vez de la automática de Unity):
// cada pantalla define a qué elemento se llega con arriba/abajo/izquierda/derecha,
// de modo que teclado y mando siempre se mueven en un orden predecible.
// ============================================================================
using System.Collections.Generic;
using UnityEngine.UI;

namespace WordRunner.UI
{
    public static class MenuNav
    {
        /// <summary>Enlaza una lista en vertical (abajo = siguiente). Con 'wrap' el último vuelve al primero.</summary>
        public static void Vertical(IList<Selectable> items, bool wrap = true)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                int up = i - 1, down = i + 1;
                if (wrap) { up = (i - 1 + items.Count) % items.Count; down = (i + 1) % items.Count; }
                nav.selectOnUp = up >= 0 && up < items.Count && items.Count > 1 ? items[up] : null;
                nav.selectOnDown = down >= 0 && down < items.Count && items.Count > 1 ? items[down] : null;
                items[i].navigation = nav;
            }
        }

        /// <summary>Enlaza una lista en horizontal (derecha = siguiente), sin dar la vuelta.</summary>
        public static void Horizontal(IList<Selectable> items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var nav = items[i].navigation;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnLeft = i > 0 ? items[i - 1] : null;
                nav.selectOnRight = i < items.Count - 1 ? items[i + 1] : null;
                items[i].navigation = nav;
            }
        }

        public static void SetUp(Selectable item, Selectable target) { var n = Explicit(item); n.selectOnUp = target; item.navigation = n; }
        public static void SetDown(Selectable item, Selectable target) { var n = Explicit(item); n.selectOnDown = target; item.navigation = n; }

        private static Navigation Explicit(Selectable item)
        {
            var n = item.navigation;
            n.mode = Navigation.Mode.Explicit;
            return n;
        }
    }
}
