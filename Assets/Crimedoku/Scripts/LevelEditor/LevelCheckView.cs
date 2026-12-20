using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panel with the problems of the level and the answer of the solver.
    /// The solver starts by itself after every change of a correct level, so the author
    /// always sees if the level has one solution. A new change stops the old run.
    /// </summary>
    public sealed class LevelCheckView : VisualElement
    {
        private const string CheckText = "Check that there is only one solution";

        // The author often changes the level many times in a row (types a name, paints cells).
        // The solver waits a little, so it does not start for every key.
        private const int StartDelayMilliseconds = 300;

        private static readonly Color GoodColor = new Color(0.5f, 0.9f, 0.5f);
        private static readonly Color BadColor = new Color(1f, 0.5f, 0.5f);
        private static readonly Color WaitColor = new Color(0.8f, 0.8f, 0.8f);

        private readonly Label _title = EditorControls.CreateHeader(string.Empty);

        // One short line that is always seen: how many solutions the level has now.
        private readonly Label _status = new Label();
        private readonly Label _problems = new Label();
        private readonly Label _solverText = new Label();
        private readonly Button _solverButton;

        private LevelDto _level;
        private LevelData _levelData;

        // null = the solver does not work now.
        private CancellationTokenSource _solving;

        /// <summary>
        /// The last answer of the solver for the level that is shown now.
        /// null = no answer yet (the solver works, was stopped, or the level has problems).
        /// </summary>
        public UniquenessResult Result { get; private set; }

        // Only when the solver gives a new answer. After Show the answer is always null,
        // and the window knows it, because it called Show itself.
        public event Action ResultChanged;

        public LevelCheckView()
        {
            style.flexShrink = 0;
            style.paddingLeft = 4;

            _status.style.unityFontStyleAndWeight = FontStyle.Bold;
            _problems.style.whiteSpace = WhiteSpace.Normal;
            _solverText.style.whiteSpace = WhiteSpace.Normal;

            ScrollView scrollView = new ScrollView();
            scrollView.style.maxHeight = 110;
            scrollView.Add(_problems);
            scrollView.Add(_solverText);

            _solverButton = new Button(OnSolverButton) { text = CheckText };

            VisualElement header = new VisualElement();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            _status.style.marginLeft = 12;
            header.Add(_title);
            header.Add(_status);

            Add(header);
            Add(scrollView);
            Add(_solverButton);
        }

        // Call it after every change of the level. The old answer of the solver
        // is about the old level, so it goes away. null = no level is open.
        public void Show(LevelDto level, LevelCheck check)
        {
            StopSolver();

            _level = level;
            _levelData = check != null && check.IsValid ? check.Level : null;
            _solverText.text = string.Empty;
            Result = null;

            // A level with problems has a wrong or no solution, so the answer would only confuse.
            _solverButton.SetEnabled(_levelData != null);

            if (check == null)
            {
                _title.text = string.Empty;
                _problems.text = string.Empty;
                ShowStatus(string.Empty, WaitColor);
                return;
            }

            _title.text = check.IsValid ? "No problems" : $"Problems: {check.Problems.Count}";
            _problems.text = string.Join("\n", check.Problems.Select(problem => $"- {problem}"));

            if (_levelData != null)
                Solve(StartDelayMilliseconds);
            else
                ShowStatus("Solutions: fix the problems first", WaitColor);
        }

        /// <summary>
        /// The short line about the solutions, for example "1 solution ✓".
        /// </summary>
        public static string CreateStatusText(UniquenessResult result)
        {
            if (result == null)
                throw new ArgumentNullException(nameof(result));

            if (result.IsUnique)
                return "1 solution \u2713";

            if (result.Solutions.Count == 0)
                return "No solution \u2717";

            // The solver stops at the second solution, so there can be more.
            return "2+ solutions \u2717";
        }

        private void ShowStatus(string text, Color color)
        {
            _status.text = text;
            _status.style.color = color;
        }

        // The window calls it too, before Unity destroys it: the solver works in another thread
        // and would go on alone.
        public void StopSolver()
        {
            _solving?.Cancel();
            _solving = null;
            _solverButton.text = CheckText;
        }

        private void OnSolverButton()
        {
            if (_solving != null)
            {
                StopSolver();
                _solverText.text = "Stopped. If it takes too long, add stronger clues.";
                ShowStatus("Solutions: stopped", WaitColor);
                return;
            }

            Solve(0);
        }

        // async: the solver can work for minutes, and Unity must not freeze.
        // It is safe in another thread: LevelData can not be changed, and the solver does not use Unity.
        // After "await" we are in the main thread again.
        private async void Solve(int delayMilliseconds)
        {
            CancellationTokenSource solving = new CancellationTokenSource();
            LevelData levelData = _levelData;

            _solving = solving;
            _solverButton.text = "Stop";
            _solverText.text = "The solver is working...";
            ShowStatus("Solutions: checking...", WaitColor);

            UniquenessResult result;

            try
            {
                if (delayMilliseconds > 0)
                    await Task.Delay(delayMilliseconds, solving.Token);

                result = await Task.Run(() => UniquenessSolver.Solve(levelData, solving.Token));
            }
            catch (OperationCanceledException)
            {
                return;
            }

            // The level was changed at the last moment, and this answer is already old.
            if (_solving != solving)
                return;

            StopSolver();
            _solverText.text = SolverReport.CreateText(_level, result);
            ShowStatus(CreateStatusText(result), result.IsUnique ? GoodColor : BadColor);
            Result = result;
            ResultChanged?.Invoke();
        }
    }
}
