using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Crimedoku.Domain.Level;
using Crimedoku.Domain.Solving;
using Crimedoku.Infrastructure.Levels;
using UnityEngine.UIElements;

namespace Crimedoku.LevelEditor
{
    /// <summary>
    /// The panel with the problems of the level and the button for the solver.
    /// </summary>
    public sealed class LevelCheckView : VisualElement
    {
        private const string CheckText = "Check that there is only one solution";

        private readonly Label _title = EditorControls.CreateHeader(string.Empty);
        private readonly Label _problems = new Label();
        private readonly Label _solverText = new Label();
        private readonly Button _solverButton;

        private LevelDto _level;
        private LevelData _levelData;

        // null = the solver does not work now.
        private CancellationTokenSource _solving;

        public LevelCheckView()
        {
            style.flexShrink = 0;
            style.paddingLeft = 4;

            _problems.style.whiteSpace = WhiteSpace.Normal;
            _solverText.style.whiteSpace = WhiteSpace.Normal;

            ScrollView scrollView = new ScrollView();
            scrollView.style.maxHeight = 110;
            scrollView.Add(_problems);
            scrollView.Add(_solverText);

            _solverButton = new Button(OnSolverButton) { text = CheckText };

            Add(_title);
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

            // A level with problems has a wrong or no solution, so the answer would only confuse.
            _solverButton.SetEnabled(_levelData != null);

            if (check == null)
            {
                _title.text = string.Empty;
                _problems.text = string.Empty;
                return;
            }

            _title.text = check.IsValid ? "No problems" : $"Problems: {check.Problems.Count}";
            _problems.text = string.Join("\n", check.Problems.Select(problem => $"- {problem}"));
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
                return;
            }

            Solve();
        }

        // async: the solver can work for minutes, and Unity must not freeze.
        // It is safe in another thread: LevelData can not be changed, and the solver does not use Unity.
        // After "await" we are in the main thread again.
        private async void Solve()
        {
            CancellationTokenSource solving = new CancellationTokenSource();
            LevelData levelData = _levelData;

            _solving = solving;
            _solverButton.text = "Stop";
            _solverText.text = "The solver is working...";

            UniquenessResult result;

            try
            {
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
        }
    }
}
