using System;
using System.Collections.Generic;
using Crimedoku.Domain.Grid;
using Crimedoku.Presentation.Input;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;

namespace Crimedoku.Tests.Presentation.Input
{
    /// <summary>
    /// Tests for MapTapArea. We call the methods of the EventSystem ourselves, with the same data.
    /// The camera draws into a texture of 100 x 200 pixels and sees 5 x 10 units, so one cell
    /// is 20 pixels. The middle of the picture, the pixel (50, 100), is the center of the cell (2, 3).
    /// </summary>
    [TestFixture]
    public class MapTapAreaTests
    {
        private const int FirstFinger = 1;
        private const int SecondFinger = 2;

        private static readonly Vector2 CenterOfCell = new Vector2(50f, 100f);
        private static readonly GridPosition Cell = new GridPosition(2, 3);

        private readonly List<Object> _created = new List<Object>();

        private MapTapArea _area;
        private List<GridPosition> _taps;
        private List<GridPosition> _starts;
        private List<Vector2> _moves;
        private List<Vector2> _ends;

        [SetUp]
        public void SetUp()
        {
            _area = CreateArea(CreateCamera());

            _taps = new List<GridPosition>();
            _starts = new List<GridPosition>();
            _moves = new List<Vector2>();
            _ends = new List<Vector2>();

            _area.CellTapped += _taps.Add;
            _area.DragStarted += _starts.Add;
            _area.DragMoved += _moves.Add;
            _area.DragEnded += _ends.Add;
        }

        [TearDown]
        public void TearDown()
        {
            // Not Destroy: it does not work outside of Play Mode.
            foreach (Object created in _created)
                Object.DestroyImmediate(created);

            _created.Clear();
        }

        // ---------- ToCell ----------

        [TestCase(50f, 100f, 2, 3)]
        [TestCase(41f, 100f, 2, 3)]
        [TestCase(39f, 100f, 1, 3)] // The left edge of the cell is 40.
        [TestCase(61f, 100f, 3, 3)]
        [TestCase(50f, 89f, 2, 2)]
        [TestCase(50f, 111f, 2, 4)]
        [TestCase(50f, 1f, 2, -2)] // Under the house.
        public void ToCell_PointOfScreen_ReturnsCellUnderIt(float x, float y, int expectedX, int expectedY)
        {
            Assert.AreEqual(new GridPosition(expectedX, expectedY), _area.ToCell(new Vector2(x, y)));
        }

        // ---------- Tap ----------

        [Test]
        public void OnPointerClick_AnyPoint_SendsCellUnderIt()
        {
            // Act
            _area.OnPointerClick(CreateEvent(FirstFinger, CenterOfCell));

            // Assert
            CollectionAssert.AreEqual(new[] { Cell }, _taps);
            CollectionAssert.IsEmpty(_starts);
        }

        // ---------- Drag ----------

        // The finger is already over the next cell when the drag starts.
        [Test]
        public void OnBeginDrag_FingerAlreadyInNextCell_SendsCellOfPress()
        {
            // Act
            _area.OnBeginDrag(CreateEvent(FirstFinger, CenterOfCell + new Vector2(20f, 0f), CenterOfCell));

            // Assert
            CollectionAssert.AreEqual(new[] { Cell }, _starts);
        }

        // Without this Unity sends a click after the drag.
        [Test]
        public void OnBeginDrag_AnyPoint_TurnsClickOff()
        {
            // Arrange
            PointerEventData eventData = CreateEvent(FirstFinger, CenterOfCell);
            eventData.eligibleForClick = true;

            // Act
            _area.OnBeginDrag(eventData);

            // Assert
            Assert.IsFalse(eventData.eligibleForClick);
        }

        [Test]
        public void Drag_OneFinger_SendsPointsOfScreen()
        {
            // Act
            _area.OnBeginDrag(CreateEvent(FirstFinger, CenterOfCell));
            _area.OnDrag(CreateEvent(FirstFinger, new Vector2(60f, 110f)));
            _area.OnDrag(CreateEvent(FirstFinger, new Vector2(70f, 120f)));
            _area.OnEndDrag(CreateEvent(FirstFinger, new Vector2(80f, 130f)));

            // Assert
            CollectionAssert.AreEqual(new[] { new Vector2(60f, 110f), new Vector2(70f, 120f) }, _moves);
            CollectionAssert.AreEqual(new[] { new Vector2(80f, 130f) }, _ends);
        }

        [Test]
        public void Drag_SecondFinger_IsIgnored()
        {
            // Arrange
            _area.OnBeginDrag(CreateEvent(FirstFinger, CenterOfCell));

            // Act
            _area.OnBeginDrag(CreateEvent(SecondFinger, new Vector2(10f, 10f)));
            _area.OnDrag(CreateEvent(SecondFinger, new Vector2(20f, 20f)));
            _area.OnEndDrag(CreateEvent(SecondFinger, new Vector2(30f, 30f)));

            // Assert
            Assert.AreEqual(1, _starts.Count);
            CollectionAssert.IsEmpty(_moves);
            CollectionAssert.IsEmpty(_ends);
        }

        [Test]
        public void Drag_SecondFingerIsLifted_FirstOneStillDrags()
        {
            // Arrange
            _area.OnBeginDrag(CreateEvent(FirstFinger, CenterOfCell));
            _area.OnBeginDrag(CreateEvent(SecondFinger, new Vector2(10f, 10f)));
            _area.OnEndDrag(CreateEvent(SecondFinger, new Vector2(30f, 30f)));

            // Act
            _area.OnEndDrag(CreateEvent(FirstFinger, new Vector2(80f, 130f)));

            // Assert
            CollectionAssert.AreEqual(new[] { new Vector2(80f, 130f) }, _ends);
        }

        [Test]
        public void OnBeginDrag_AfterEndOfOldDrag_OtherFingerCanDrag()
        {
            // Arrange
            _area.OnBeginDrag(CreateEvent(FirstFinger, CenterOfCell));
            _area.OnEndDrag(CreateEvent(FirstFinger, CenterOfCell));

            // Act
            _area.OnBeginDrag(CreateEvent(SecondFinger, CenterOfCell));

            // Assert
            Assert.AreEqual(2, _starts.Count);
        }

        // ---------- Mistakes ----------

        [Test]
        public void ToCell_NoCamera_ThrowsWithClearMessage()
        {
            // Arrange
            MapTapArea area = CreateArea(null);

            // Act
            var exception = Assert.Throws<InvalidOperationException>(() => area.ToCell(CenterOfCell));

            // Assert
            Assert.AreEqual("Camera is not assigned.", exception.Message);
        }

        // ---------- Helpers ----------

        private static PointerEventData CreateEvent(int pointerId, Vector2 position)
        {
            return CreateEvent(pointerId, position, position);
        }

        private static PointerEventData CreateEvent(int pointerId, Vector2 position, Vector2 pressPosition)
        {
            return new PointerEventData(null)
            {
                pointerId = pointerId,
                position = position,
                pressPosition = pressPosition
            };
        }

        // A texture gives the camera the same size on every computer. Without it the size
        // is the size of the Game window.
        private Camera CreateCamera()
        {
            RenderTexture texture = new RenderTexture(100, 200, 16);

            Camera camera = new GameObject("Camera").AddComponent<Camera>();
            camera.targetTexture = texture;
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.transform.position = new Vector3(Cell.X, Cell.Y, -10f);

            // The camera first: a texture that is still used by a camera gives an error in the Console.
            _created.Add(camera.gameObject);
            _created.Add(texture);
            return camera;
        }

        // The field is private, so we fill it like the Inspector does.
        private MapTapArea CreateArea(Camera camera)
        {
            MapTapArea area = new GameObject("MapTapArea").AddComponent<MapTapArea>();
            _created.Add(area.gameObject);

            SerializedObject serializedArea = new SerializedObject(area);
            serializedArea.FindProperty("_camera").objectReferenceValue = camera;
            serializedArea.ApplyModifiedPropertiesWithoutUndo();

            return area;
        }
    }
}
