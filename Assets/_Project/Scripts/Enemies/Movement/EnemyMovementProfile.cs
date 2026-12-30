using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class WeightedMovement
{
    public EnemyMovementBehaviour behaviour;
    [Min(0f)] public float weight = 1f;
}

// Jak porusza się dany typ wroga: zestaw zachowań i "ciężkość" ruchu.
[Serializable]
public class EnemyMovementProfile
{
    [Tooltip("Pusta lista = prosty pościg za celem.")]
    public List<WeightedMovement> behaviours = new();

    [Tooltip("Jak szybko zmienia prędkość (jednostki/s²). Mniej = większa bezwładność.")]
    [Min(0.1f)] public float acceleration = 10f;

    [Tooltip("Jak szybko skręca (stopnie/s). Mniej = szersze łuki.")]
    [Min(1f)] public float turnSpeed = 240f;
}
