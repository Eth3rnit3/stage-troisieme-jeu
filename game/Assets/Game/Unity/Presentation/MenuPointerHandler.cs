using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Unity.Presentation
{
    /// <summary>Signale le survol d'une option de menu par la souris (l'aperçu suit l'option survolée).</summary>
    public sealed class MenuPointerHandler : MonoBehaviour, IPointerEnterHandler
    {
        public Action Entered;

        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
    }
}
