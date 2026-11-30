namespace PotionLab
{
    /// <summary>Something in the scene the player can click or tap. Found by WorldPointer through the object's collider.</summary>
    public interface IClickable
    {
        /// <summary>What this click is, so the tutorial's ClickGate can allow or refuse it.</summary>
        PlayerClick Click { get; }

        void OnClick();
    }
}
