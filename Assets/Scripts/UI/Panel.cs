using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slopocalypse
{
    /// <summary>Base for overlay panels. Selects a button on show so keyboard/gamepad navigation works.</summary>
    public abstract class Panel : MonoBehaviour
    {
        public Selectable firstSelected;

        bool wired;

        /// <summary>Hook up button listeners once (panels may start inactive).</summary>
        protected abstract void Wire();

        void EnsureWired()
        {
            if (wired) return;
            wired = true;
            Wire();
        }

        protected virtual void Awake() => EnsureWired();

        public virtual void Show()
        {
            EnsureWired();
            gameObject.SetActive(true);
            if (firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        public virtual void Hide() => gameObject.SetActive(false);
    }
}
