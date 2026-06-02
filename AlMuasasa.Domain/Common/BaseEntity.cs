namespace AlMuasasa.Domain.Common
{
    /// <summary>
    /// Base entity for all domain entities
    /// </summary>
    public abstract class BaseEntity
    {
        public int Id { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        /// <summary>
        /// Soft delete flag
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
