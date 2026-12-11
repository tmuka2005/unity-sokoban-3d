using System;
using UnityEngine;

[Serializable]
public struct Prefab<C> where C : Component
{
  [SerializeField]
  private C asset;

  internal readonly C Asset => asset;
}
