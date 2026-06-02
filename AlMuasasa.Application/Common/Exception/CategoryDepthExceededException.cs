using System;

namespace AlMuasasa.Application.Common.Exceptions
{
    /// <summary>
    /// Thrown when attempting to create a category beyond the maximum allowed depth
    /// </summary>
    public class CategoryDepthExceededException : Exception
    {
        public CategoryDepthExceededException(int attemptedLevel, int maxLevel)
            : base($"Cannot create category at level {attemptedLevel}. Maximum allowed depth is {maxLevel}.")
        {
            AttemptedLevel = attemptedLevel;
            MaxLevel = maxLevel;
        }

        public int AttemptedLevel { get; }
        public int MaxLevel { get; } = 3;
    }
}