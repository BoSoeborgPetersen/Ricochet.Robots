namespace Ricochet.Robots.Model;

/// <summary>Clockwise, so the next direction is a quarter turn to the right.</summary>
public enum Direction { Left, Up, Right, Down }

public enum GameState { RoundReady, RoundInProgress, RoundDone, GameDone }

public enum PieceColor { None, Purple, Blue, Green, Yellow, Red }

public enum GoalSymbol { Gear, Bolt, Battery, Magnet, Any }
