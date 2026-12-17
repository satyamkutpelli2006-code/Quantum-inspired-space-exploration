using System;
using System.Collections.Generic;

namespace QuantumVerse.Quantum
{
    public interface IQuantumObservable
    {
        string EntityId { get; }
        SuperpositionState State { get; }
        bool IsCollapsed { get; }
        QuantumStateDefinition CollapsedState { get; }
        float CurrentEntropy { get; }

        event Action<ObservationModifier> OnObservationProcessed;
        event Action<QuantumStateDefinition> OnStateCollapsed;

        void ApplyObservation(ObservationModifier observation);
        QuantumStateDefinition TriggerCollapse(int seed);
    }
}
