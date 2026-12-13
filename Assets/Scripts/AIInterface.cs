using System.Collections;

// Contract for computer controlled units. The battle director only knows this interface,
// so new AI behaviours can be dropped in without touching the turn system.

public interface AIInterface
{
    /// <summary>Executes one full turn. Yield on anything that takes time (movement, attacks).</summary>
    IEnumerator RunTurn();
}
