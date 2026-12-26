using UnityEngine;

public class BuildableStructure : MonoBehaviour
{
    public enum PieceType { Foundation, Ceiling, HalfWall, Roof, Wall, Stairs }
    public enum MaterialTier { Wood, Stone, Metal, HighQualityMetal }

    [SerializeField] private PieceType pieceType;
    [SerializeField] private MaterialTier materialTier;

    public PieceType Type => pieceType;
    public MaterialTier Tier => materialTier;

    public void SetData(PieceType type, MaterialTier tier)
    {
        pieceType = type;
        materialTier = tier;
    }
}
