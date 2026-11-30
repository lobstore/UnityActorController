using UnityEngine;

namespace LOGIYGames
{
    public interface IRotationStrategy
    {
        Quaternion GetRotation();
    }

    public interface IImmediateRotationStrategy : IRotationStrategy
    {
    }
}
