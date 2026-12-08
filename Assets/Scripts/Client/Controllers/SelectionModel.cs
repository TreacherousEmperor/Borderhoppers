using System;
using Game.Core;

namespace Game.Client
{
    /// <summary>
    /// Co má hráč právě vybráno. Je to čistě stav UI (ne herní stav), proto žije v Client vrstvě.
    /// Outline, čára cesty i HUD ho jen sledují přes událost Changed.
    /// </summary>
    public sealed class SelectionModel
    {
        public Unit Selected { get; private set; }
        public event Action<Unit> Changed;

        public void Set(Unit unit)
        {
            if (unit == Selected) return;
            Selected = unit;
            Changed?.Invoke(unit);
        }
    }
}
