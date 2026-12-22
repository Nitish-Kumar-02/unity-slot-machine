using SlotMachine.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Game
{
    /// <summary>One symbol cell inside a reel strip.</summary>
    [RequireComponent(typeof(Image))]
    public class SymbolView : MonoBehaviour
    {
        private Image _image;
        public SymbolDefinition Symbol { get; private set; }

        private void Awake() => _image = GetComponent<Image>();

        public void Bind(SymbolDefinition symbol)
        {
            Symbol = symbol;
            if (_image == null) _image = GetComponent<Image>();
            _image.sprite = symbol != null ? symbol.Sprite : null;
            _image.preserveAspect = true;
            _image.enabled = symbol != null && symbol.Sprite != null;
        }
    }
}
