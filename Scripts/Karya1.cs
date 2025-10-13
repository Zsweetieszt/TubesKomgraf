namespace Godot;

using Godot;
using System;
using System.Collections.Generic;
using System.Numerics; // For Matrix4x4

public partial class Karya1 : Node2D
{
	private BentukDasar _bentukDasar = new BentukDasar();
	private TransformasiFast _transformasi = new TransformasiFast();
	
	// Game state
	private List<PatternBlock> _blocks = new List<PatternBlock>();
	private PatternBlock _selectedBlock = null;
	private Vector2 _dragOffset = Vector2.Zero;
	private bool _isDragging = false;
	
	// Outline template (dinosaur shape)
	private List<OutlineSegment> _dinoOutline = new List<OutlineSegment>();
	
	// HUD variables
	private float _gameTime = 0f;
	private int _score = 0;
	private Label _hudLabel;
	private Label _fpsLabel;
	private Label _instructionLabel;
	private bool _gameWon = false;
	
	// UI Buttons for adding shapes
	private VBoxContainer _shapeButtons;
	
	// Snap distance and rotation tolerance
	private const float SNAP_DISTANCE = 20f;
	private const float ROTATION_TOLERANCE = 0.1f; // ~5.7 degrees
	
	public override void _Ready()
	{
		ScreenUtils.Initialize(GetViewport());
		SetupUI();
		LoadChallenge();
		QueueRedraw();
	}
	
	private void SetupUI()
	{
		// Create HUD
		_hudLabel = new Label();
		_hudLabel.Position = new Vector2(10, 10);
		_hudLabel.AddThemeColorOverride("font_color", Colors.Black);
		_hudLabel.AddThemeFontSizeOverride("font_size", 16);
		AddChild(_hudLabel);
		
		_fpsLabel = new Label();
		_fpsLabel.Position = new Vector2(10, 35);
		_fpsLabel.AddThemeColorOverride("font_color", Colors.Black);
		_fpsLabel.AddThemeFontSizeOverride("font_size", 14);
		AddChild(_fpsLabel);
		
		_instructionLabel = new Label();
		_instructionLabel.Position = new Vector2(10, 60);
		_instructionLabel.AddThemeColorOverride("font_color", Colors.DarkBlue);
		_instructionLabel.AddThemeFontSizeOverride("font_size", 12);
		_instructionLabel.Text = "Controls: R/E = Rotate | Delete = Delete Block | Click shape buttons to add";
		AddChild(_instructionLabel);
		
		// Create shape buttons with scroll
		var scrollContainer = new ScrollContainer();
		scrollContainer.Position = new Vector2(10, 100);
		scrollContainer.CustomMinimumSize = new Vector2(180, 400);
		AddChild(scrollContainer);
		
		_shapeButtons = new VBoxContainer();
		scrollContainer.AddChild(_shapeButtons);
		
		// Add all available shapes
		AddShapeButton("Persegi", BlockType.Square);
		AddShapeButton("Persegi Panjang", BlockType.Rectangle);
		AddShapeButton("Segitiga Siku", BlockType.RightTriangle);
		AddShapeButton("Trapesium Siku", BlockType.RightTrapezoid);
		AddShapeButton("Trapesium Sama Kaki", BlockType.IsoscelesTrapezoid);
		AddShapeButton("Jajar Genjang", BlockType.Parallelogram);
		AddShapeButton("Lingkaran", BlockType.Circle);
		AddShapeButton("Elips", BlockType.Ellipse);
		
		// Reset button
		var resetBtn = new Button();
		resetBtn.Text = "Reset Challenge";
		resetBtn.Position = new Vector2(220, ScreenUtils.ScreenHeight - 100);
		resetBtn.Pressed += ResetGame;
		AddChild(resetBtn);
		
		// Clear all button
		var clearBtn = new Button();
		clearBtn.Text = "Clear All Blocks";
		clearBtn.Position = new Vector2(220, ScreenUtils.ScreenHeight - 130);
		clearBtn.Pressed += ClearAllBlocks;
		AddChild(clearBtn);
	}
	
	private void AddShapeButton(string name, BlockType type)
	{
		var btn = new Button();
		btn.Text = name;
		btn.CustomMinimumSize = new Vector2(160, 30);
		btn.Pressed += () => AddBlock(type);
		_shapeButtons.AddChild(btn);
	}
	
	private void LoadChallenge()
	{
		_dinoOutline.Clear();
		_blocks.Clear();
		_gameWon = false;
		_score = 0;
		_gameTime = 0f;
		_selectedBlock = null;
		
		// Center position for dinosaur
		Vector2 centerPos = new Vector2(640, 360);
		
		CreateSimpleDino(centerPos);
		
		QueueRedraw();
	}
	
	private void CreateSimpleDino(Vector2 center)
	{
		// Body - persegi panjang horizontal (80x60)
		_dinoOutline.Add(new OutlineSegment
		{
			Type = BlockType.Rectangle,
			Position = center + new Vector2(0, 0),
			Size = new Vector2(80, 60),
			Rotation = 0,
			Color = new Godot.Color(0.7f, 0.7f, 0.7f, 0.4f)
		});
		
		// Neck - persegi (40x40)
		_dinoOutline.Add(new OutlineSegment
		{
			Type = BlockType.Square,
			Position = center + new Vector2(-50, -50),
			Size = new Vector2(40, 40),
			Rotation = 0,
			Color = new Godot.Color(0.7f, 0.7f, 0.7f, 0.4f)
		});
		
		// Head - segitiga siku (30x30)
		_dinoOutline.Add(new OutlineSegment
		{
			Type = BlockType.RightTriangle,
			Position = center + new Vector2(-60, -90),
			Size = new Vector2(30, 30),
			Rotation = 0,
			Color = new Godot.Color(0.7f, 0.7f, 0.7f, 0.4f)
		});
		
		// Tail - trapesium siku (60x40)
		_dinoOutline.Add(new OutlineSegment
		{
			Type = BlockType.RightTrapezoid,
			Position = center + new Vector2(80, -10),
			Size = new Vector2(60, 40),
			Rotation = 0,
			Color = new Godot.Color(0.7f, 0.7f, 0.7f, 0.4f)
		});
	}
	
	private void AddBlock(BlockType type)
	{
		var block = new PatternBlock
		{
			Type = type,
			Position = new Vector2(300, 300),
			Size = GetDefaultSizeForType(type),
			Rotation = 0,
			Color = GetColorForType(type),
			IsPlaced = false
		};
		
		_blocks.Add(block);
		_selectedBlock = block;
		QueueRedraw();
	}
	
	private Vector2 GetDefaultSizeForType(BlockType type)
	{
		return type switch
		{
			BlockType.Square => new Vector2(40, 40),
			BlockType.Rectangle => new Vector2(80, 60),
			BlockType.RightTriangle => new Vector2(30, 30),
			BlockType.RightTrapezoid => new Vector2(60, 40),
			BlockType.IsoscelesTrapezoid => new Vector2(50, 35),
			BlockType.Parallelogram => new Vector2(40, 25),
			BlockType.Circle => new Vector2(15, 15),
			BlockType.Ellipse => new Vector2(20, 30),
			_ => new Vector2(50, 50)
		};
	}
	
	private Godot.Color GetColorForType(BlockType type)
	{
		return type switch
		{
			BlockType.Square => ColorUtils.ColorStorage(1),
			BlockType.Rectangle => ColorUtils.ColorStorage(4),
			BlockType.RightTriangle => ColorUtils.ColorStorage(3),
			BlockType.RightTrapezoid => ColorUtils.ColorStorage(2),
			BlockType.IsoscelesTrapezoid => ColorUtils.ColorStorage(5),
			BlockType.Parallelogram => ColorUtils.ColorStorage(7),
			BlockType.Circle => ColorUtils.ColorStorage(8),
			BlockType.Ellipse => ColorUtils.ColorStorage(9),
			_ => Colors.White
		};
	}
	
	public override void _Process(double delta)
	{
		if (!_gameWon)
		{
			_gameTime += (float)delta;
		}
		
		// Update HUD
		int placedCount = 0;
		foreach (var outline in _dinoOutline)
		{
			if (outline.IsFilled) placedCount++;
		}
		
		_hudLabel.Text = $"Time: {_gameTime:F1}s | Score: {_score} | Placed: {placedCount}/{_dinoOutline.Count}";
		_fpsLabel.Text = $"FPS: {Engine.GetFramesPerSecond()} | Blocks: {_blocks.Count}";
		
		// Check win condition
		if (!_gameWon && CheckWinCondition())
		{
			_gameWon = true;
			_score += 1000;
			GD.Print("You Win! Challenge Complete!");
		}
	}
	
	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventMouseButton mouseButton)
		{
			if (mouseButton.ButtonIndex == MouseButton.Left)
			{
				if (mouseButton.Pressed)
				{
					HandleMouseDown(mouseButton.Position);
				}
				else
				{
					HandleMouseUp();
				}
			}
			else if (mouseButton.ButtonIndex == MouseButton.Right && mouseButton.Pressed)
			{
				HandleRightClick(mouseButton.Position);
			}
		}
		else if (@event is InputEventMouseMotion mouseMotion)
		{
			if (_isDragging && _selectedBlock != null)
			{
				HandleMouseDrag(mouseMotion.Position);
			}
		}
		else if (@event is InputEventKey keyEvent && keyEvent.Pressed)
		{
			if (_selectedBlock != null)
			{
				if (keyEvent.Keycode == Key.R)
				{
					_selectedBlock.Rotation += Mathf.DegToRad(15);
					QueueRedraw();
				}
				else if (keyEvent.Keycode == Key.E)
				{
					_selectedBlock.Rotation -= Mathf.DegToRad(15);
					QueueRedraw();
				}
				else if (keyEvent.Keycode == Key.Delete || keyEvent.Keycode == Key.Backspace)
				{
					DeleteSelectedBlock();
				}
			}
		}
	}
	
	private void HandleMouseDown(Vector2 mousePos)
	{
		// Check if clicking on a block (reverse order to get topmost)
		for (int i = _blocks.Count - 1; i >= 0; i--)
		{
			// Skip blocks that are already placed
			if (_blocks[i].IsPlaced)
				continue;
				
			if (IsPointInBlock(_blocks[i], mousePos))
			{
				_selectedBlock = _blocks[i];
				_isDragging = true;
				_dragOffset = mousePos - _selectedBlock.Position;
				
				// Move to front
				_blocks.RemoveAt(i);
				_blocks.Add(_selectedBlock);
				QueueRedraw();
				return;
			}
		}
		
		// Deselect if clicking empty space
		_selectedBlock = null;
		QueueRedraw();
	}
	
	private void HandleRightClick(Vector2 mousePos)
	{
		// Right click to delete block
		for (int i = _blocks.Count - 1; i >= 0; i--)
		{
			if (IsPointInBlock(_blocks[i], mousePos))
			{
				DeleteBlock(_blocks[i]);
				return;
			}
		}
	}
	
	private void HandleMouseUp()
	{
		if (_selectedBlock != null && _isDragging)
		{
			// Try to snap to outline
			string result = SnapToOutline(_selectedBlock);
			if (result != "")
			{
				GD.Print(result);
			}
		}
		
		_isDragging = false;
		QueueRedraw();
	}
	
	private void HandleMouseDrag(Vector2 mousePos)
	{
		if (_selectedBlock != null)
		{
			_selectedBlock.Position = mousePos - _dragOffset;
			QueueRedraw();
		}
	}
	
	private bool IsPointInBlock(PatternBlock block, Vector2 point)
	{
		List<Vector2> points = GetShapePoints(block.Type, block.Position, block.Size, block.Rotation);
		
		// Use ray casting algorithm for point in polygon
		bool inside = false;
		for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
		{
			if ((points[i].Y > point.Y) != (points[j].Y > point.Y) &&
				point.X < (points[j].X - points[i].X) * (point.Y - points[i].Y) / (points[j].Y - points[i].Y) + points[i].X)
			{
				inside = !inside;
			}
		}
		return inside;
	}
	
	private string SnapToOutline(PatternBlock block)
	{
		OutlineSegment closestOutline = null;
		float closestDistance = float.MaxValue;
		
		foreach (var outline in _dinoOutline)
		{
			if (outline.Type == block.Type && !outline.IsFilled)
			{
				float distance = block.Position.DistanceTo(outline.Position);
				if (distance < SNAP_DISTANCE && distance < closestDistance)
				{
					closestDistance = distance;
					closestOutline = outline;
				}
			}
		}
		
		if (closestOutline != null)
		{
			// Check if size matches exactly
			if (!IsSizeMatch(block.Size, closestOutline.Size))
			{
				return $"Size mismatch! Block: {block.Size}, Required: {closestOutline.Size}";
			}
			
			// Check if rotation matches (within tolerance)
			if (!IsRotationMatch(block.Rotation, closestOutline.Rotation))
			{
				float blockDeg = Mathf.RadToDeg(block.Rotation) % 360;
				float outlineDeg = Mathf.RadToDeg(closestOutline.Rotation) % 360;
				return $"Rotation mismatch! Block: {blockDeg:F1}°, Required: {outlineDeg:F1}°";
			}
			
			// Perfect match - snap it!
			block.Position = closestOutline.Position;
			block.Rotation = closestOutline.Rotation;
			block.Size = closestOutline.Size;
			block.IsPlaced = true;
			closestOutline.IsFilled = true;
			_score += 100;
			
			return "Perfect! Block snapped successfully!";
		}
		
		return "";
	}
	
	private bool IsSizeMatch(Vector2 size1, Vector2 size2)
	{
		const float SIZE_TOLERANCE = 1f; // 1 pixel tolerance
		return Mathf.Abs(size1.X - size2.X) < SIZE_TOLERANCE && 
			   Mathf.Abs(size1.Y - size2.Y) < SIZE_TOLERANCE;
	}
	
	private bool IsRotationMatch(float rot1, float rot2)
	{
		// Normalize rotations to 0-2PI range
		rot1 = rot1 % (Mathf.Pi * 2);
		rot2 = rot2 % (Mathf.Pi * 2);
		
		if (rot1 < 0) rot1 += Mathf.Pi * 2;
		if (rot2 < 0) rot2 += Mathf.Pi * 2;
		
		float diff = Mathf.Abs(rot1 - rot2);
		
		// Check if difference is small or close to 360 degrees
		return diff < ROTATION_TOLERANCE || diff > (Mathf.Pi * 2 - ROTATION_TOLERANCE);
	}
	
	private void DeleteSelectedBlock()
	{
		if (_selectedBlock != null)
		{
			DeleteBlock(_selectedBlock);
		}
	}
	
	private void DeleteBlock(PatternBlock block)
	{
		// If block was placed, free the outline
		if (block.IsPlaced)
		{
			foreach (var outline in _dinoOutline)
			{
				if (outline.IsFilled && outline.Type == block.Type && 
					outline.Position.DistanceTo(block.Position) < 1f)
				{
					outline.IsFilled = false;
					_score = Mathf.Max(0, _score - 100);
					break;
				}
			}
		}
		
		_blocks.Remove(block);
		if (_selectedBlock == block)
		{
			_selectedBlock = null;
		}
		
		QueueRedraw();
		GD.Print("Block deleted");
	}
	
	private void ClearAllBlocks()
	{
		_blocks.Clear();
		_selectedBlock = null;
		
		// Reset all outlines
		foreach (var outline in _dinoOutline)
		{
			outline.IsFilled = false;
		}
		
		_score = 0;
		QueueRedraw();
		GD.Print("All blocks cleared");
	}
	
	private bool CheckWinCondition()
	{
		foreach (var outline in _dinoOutline)
		{
			if (!outline.IsFilled)
				return false;
		}
		return true;
	}
	
	private void ResetGame()
	{
		LoadChallenge();
	}
	
	public override void _Draw()
	{
		// Draw outline segments
		foreach (var outline in _dinoOutline)
		{
			DrawOutlineSegment(outline);
		}
		
		// Draw blocks
		foreach (var block in _blocks)
		{
			DrawBlock(block);
		}
		
		// Draw win message
		if (_gameWon)
		{
			var font = ThemeDB.FallbackFont;
			int fontSize = 48;
			string winText = "YOU WIN!";
			Vector2 textSize = font.GetStringSize(winText, HorizontalAlignment.Left, -1, fontSize);
			Vector2 textPos = new Vector2(ScreenUtils.ScreenWidth / 2 - textSize.X / 2, 100);
			
			// Draw shadow
			DrawString(font, textPos + new Vector2(2, 2), winText, HorizontalAlignment.Left, -1, fontSize, Colors.Black);
			// Draw text
			DrawString(font, textPos, winText, HorizontalAlignment.Left, -1, fontSize, Colors.Gold);
		}
	}
	
	private void DrawOutlineSegment(OutlineSegment segment)
	{
		List<Vector2> points = GetShapePoints(segment.Type, segment.Position, segment.Size, segment.Rotation);
		
		// Draw filled background if not filled yet
		if (!segment.IsFilled)
		{
			DrawFilledShape(points, segment.Color);
		}
		
		// Draw outline border
		var outlinePoints = _bentukDasar.Polygon(points);
		Godot.Color borderColor = segment.IsFilled ? Colors.Green : Colors.DarkGray;
		GraphicsUtils.PutPixelAll(this, outlinePoints, color: borderColor);
	}
	
	private void DrawBlock(PatternBlock block)
	{
		List<Vector2> points = GetShapePoints(block.Type, block.Position, block.Size, block.Rotation);
		
		// Draw filled shape
		DrawFilledShape(points, block.Color);
		
		// Draw outline
		var outlinePoints = _bentukDasar.Polygon(points);
		GraphicsUtils.PutPixelAll(this, outlinePoints, color: Colors.Black);
		
		// Highlight selected block with white dashed line
		if (_selectedBlock == block && !block.IsPlaced)
		{
			DrawDashedOutline(points, Colors.White, 5, 5);
		}
	}
	
	private void DrawDashedOutline(List<Vector2> points, Godot.Color color, int dashLength, int gapLength)
	{
		for (int i = 0; i < points.Count; i++)
		{
			Vector2 start = points[i];
			Vector2 end = points[(i + 1) % points.Count];
			
			DrawDashedLine(start, end, color, dashLength, gapLength);
		}
	}
	
	private void DrawDashedLine(Vector2 start, Vector2 end, Godot.Color color, int dashLength, int gapLength)
	{
		Vector2 direction = (end - start).Normalized();
		float totalLength = start.DistanceTo(end);
		float currentLength = 0;
		bool isDash = true;
		
		while (currentLength < totalLength)
		{
			float segmentLength = isDash ? dashLength : gapLength;
			float nextLength = Mathf.Min(currentLength + segmentLength, totalLength);
			
			if (isDash)
			{
				Vector2 segmentStart = start + direction * currentLength;
				Vector2 segmentEnd = start + direction * nextLength;
				
				// Draw the dash segment using Bresenham line
				DrawLine(segmentStart, segmentEnd, color, 2);
			}
			
			currentLength = nextLength;
			isDash = !isDash;
		}
	}
	
	private List<Vector2> GetShapePoints(BlockType type, Vector2 pos, Vector2 size, float rotation)
	{
		List<Vector2> points = new List<Vector2>();
		
		// Calculate base position (top-left for most shapes)
		Vector2 basePos = pos - size / 2;
		
		switch (type)
		{
			case BlockType.Square:
				// Use Primitif.Persegi
				points = _bentukDasar.Persegi(basePos.X, basePos.Y, size.X);
				break;
				
			case BlockType.Rectangle:
				// Use Primitif.PersegiPanjang
				points = _bentukDasar.PersegiPanjang(basePos.X, basePos.Y, size.X, size.Y);
				break;
				
			case BlockType.RightTriangle:
				// Use Primitif.SegitigaSiku
				points = _bentukDasar.SegitigaSiku(basePos, (int)size.X, (int)size.Y);
				break;
				
			case BlockType.RightTrapezoid:
				// Use Primitif.TrapesiumSiku
				int panjangAtas = (int)(size.X * 0.6f);
				points = _bentukDasar.TrapesiumSiku(basePos, panjangAtas, (int)size.X, (int)size.Y);
				break;
				
			case BlockType.IsoscelesTrapezoid:
				// Use Primitif.TrapesiumSamaKaki
				int panjangAtasTrapesium = (int)(size.X * 0.6f);
				points = _bentukDasar.TrapesiumSamaKaki(basePos + new Vector2(size.X/2, 0), 
														 panjangAtasTrapesium, (int)size.X, (int)size.Y);
				break;
				
			case BlockType.Parallelogram:
				// Use Primitif.JajarGenjang
				int jarakBeda = (int)(size.X * 0.25f);
				points = _bentukDasar.JajarGenjang(basePos + new Vector2(jarakBeda, 0), 
													(int)size.X, (int)size.Y, jarakBeda);
				break;
				
			case BlockType.Circle:
				// Use Primitif.CircleMidPoint
				points = _bentukDasar.Lingkaran(pos, (int)size.X);
				break;
				
			case BlockType.Ellipse:
				// Use Primitif.EllipseMidpoint
				points = _bentukDasar.Elips(pos, (int)size.X, (int)size.Y);
				break;
		}
		
		// Apply transformations using TransformasiFast (NOT built-in Godot)
		if (rotation != 0)
		{
			// Get center of shape for rotation
			Vector2 center = GetShapeCenter(points);
			
			// Apply rotation transformation using custom matrix
			Matrix4x4 matrix = TransformasiFast.Identity();
			_transformasi.RotationClockwise(ref matrix, rotation, center);
			points = _transformasi.GetTransformPoint(matrix, points);
		}
		
		return points;
	}
	
	private Vector2 GetShapeCenter(List<Vector2> points)
	{
		if (points.Count == 0) return Vector2.Zero;
		
		Vector2 sum = Vector2.Zero;
		foreach (var p in points)
		{
			sum += p;
		}
		return sum / points.Count;
	}
	
	private void DrawFilledShape(List<Vector2> points, Godot.Color color)
	{
		if (points.Count < 3) return;
		
		// Get bounding box
		float minY = float.MaxValue;
		float maxY = float.MinValue;
		float minX = float.MaxValue;
		float maxX = float.MinValue;
		
		foreach (var p in points)
		{
			minY = Mathf.Min(minY, p.Y);
			maxY = Mathf.Max(maxY, p.Y);
			minX = Mathf.Min(minX, p.X);
			maxX = Mathf.Max(maxX, p.X);
		}
		
		// Scanline fill algorithm with proper edge handling
		for (int y = (int)Mathf.Floor(minY); y <= (int)Mathf.Ceil(maxY); y++)
		{
			List<float> intersections = new List<float>();
			
			for (int i = 0; i < points.Count; i++)
			{
				Vector2 p1 = points[i];
				Vector2 p2 = points[(i + 1) % points.Count];
				
				// Ensure p1.Y <= p2.Y for consistent edge direction
				if (p1.Y > p2.Y)
				{
					Vector2 temp = p1;
					p1 = p2;
					p2 = temp;
				}
				
				// Check if scanline intersects this edge
				// Use inclusive lower bound, exclusive upper bound to avoid double-counting vertices
				if (p1.Y <= y && p2.Y > y)
				{
					// Calculate intersection point
					if (Mathf.Abs(p2.Y - p1.Y) > 0.0001f) // Avoid division by zero
					{
						float t = (y - p1.Y) / (p2.Y - p1.Y);
						float x = p1.X + t * (p2.X - p1.X);
						intersections.Add(x);
					}
				}
			}
			
			// Sort intersections from left to right
			intersections.Sort();
			
			// Fill between pairs of intersections
			for (int i = 0; i < intersections.Count - 1; i += 2)
			{
				int xStart = (int)Mathf.Floor(intersections[i]);
				int xEnd = (int)Mathf.Ceil(intersections[i + 1]);
				
				for (int x = xStart; x <= xEnd; x++)
				{
					GraphicsUtils.PutPixel(this, x, y, color);
				}
			}
		}
	}
	
	public override void _ExitTree()
	{
		NodeUtils.DisposeAndNull(_bentukDasar, "_bentukDasar");
		NodeUtils.DisposeAndNull(_transformasi, "_transformasi");
		base._ExitTree();
	}
}

public enum BlockType
{
	Square,
	Rectangle,
	RightTriangle,
	RightTrapezoid,
	IsoscelesTrapezoid,
	Parallelogram,
	Circle,
	Ellipse
}

public class PatternBlock
{
	public BlockType Type { get; set; }
	public Vector2 Position { get; set; }
	public Vector2 Size { get; set; }
	public float Rotation { get; set; }
	public Godot.Color Color { get; set; }
	public bool IsPlaced { get; set; }
}

public class OutlineSegment
{
	public BlockType Type { get; set; }
	public Vector2 Position { get; set; }
	public Vector2 Size { get; set; }
	public float Rotation { get; set; }
	public Godot.Color Color { get; set; }
	public bool IsFilled { get; set; }
}
