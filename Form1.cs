using System.Diagnostics;

namespace SudokuSolver
{
    public partial class Form1 : Form
    {
        private int[,] grid = new int[9, 9];      // 0 = empty cell
        private bool[,] given = new bool[9, 9];   // true = original puzzle clue
        private bool solved = false;
        private Font? boldFont;
        private bool stopRequested = false;

        public Form1()
        {
            InitializeComponent();
            label1.Text = "";
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            BuildGrid();
        }

        private void BuildGrid()
        {
            var cellSize = 30;
            dataGridView1.AllowUserToAddRows = false;
            dataGridView1.RowHeadersVisible = false;
            dataGridView1.ColumnHeadersVisible = false;
            dataGridView1.AllowUserToResizeColumns = false;
            dataGridView1.AllowUserToResizeRows = false;

            dataGridView1.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dataGridView1.ScrollBars = ScrollBars.None;
            dataGridView1.RowTemplate.Height = cellSize;

            for (int x = 0; x < 9; x++)
            {
                dataGridView1.Columns.Add(null, null);
                dataGridView1.Columns[x].Width = cellSize;
            }
            dataGridView1.Rows.Add(9);

            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 9; c++)
                {
                    StyleCell(r, c, false);
                }
            }

            int w = dataGridView1.Columns.GetColumnsWidth(DataGridViewElementStates.Visible);
            int h = dataGridView1.Rows.GetRowsHeight(DataGridViewElementStates.Visible);
            dataGridView1.ClientSize = new Size(w + 2, h + 2);
            ClientSize = new Size(
                dataGridView1.Right + dataGridView1.Left,
                dataGridView1.Bottom + dataGridView1.Top - startButton.Height);
        }

        private bool IsValid(int row, int col)
        {
            var value = grid[row, col];

            // Check row and column
            for (int i = 0; i < 9; i++)
            {
                if (i != col && grid[row, i] == value)
                    return false;
                if (i != row && grid[i, col] == value)
                    return false;
            }

            // Check 3x3 group
            var groupRow = row - row % 3;
            var groupCol = col - col % 3;
            for (int r = groupRow; r < groupRow + 3; r++)
            {
                for (int c = groupCol; c < groupCol + 3; c++)
                {
                    if (r == row && c == col)
                        continue;
                    if (grid[r, c] == value)
                        return false;
                }
            }

            return true;
        }

        private async Task<bool> Solve()
        {
            var stopWatch = new Stopwatch();
            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 9; c++)
                {
                    var text = Convert.ToString(dataGridView1[c, r].Value);
                    grid[r, c] = int.TryParse(text, out var v)
                                 && v is >= 1 and <= 9 ? v : 0;

                    given[r, c] = grid[r, c] != 0;
                    StyleCell(r, c, given[r, c]);
                }
            }

            stopWatch.Restart();

            var pos = 0;
            var step = 1;

            while (pos >= 0 && pos < 81 && !stopRequested)
            {
                var row = pos / 9;
                var col = pos % 9;

                // Skip given cells
                if (given[row, col])
                {
                    pos += step;
                    continue;
                }

                do
                {
                    grid[row, col]++;
                    if (grid[row, col] > 9)
                    {
                        grid[row, col] = 0;
                        ShowCell(row, col, stopWatch);
                        step = -1;
                        break;
                    }

                    ShowCell(row, col, stopWatch);

                    if (IsValid(row, col))
                    {
                        step = 1;
                        break;
                    }
                } while (true && !stopRequested);

                pos += step;
                if (stopWatch.ElapsedMilliseconds % 100 == 0)
                {
                    await Task.Delay(1);
                }
            }

            stopWatch.Stop();
            label1.Text = $"Elapsed: {stopWatch?.Elapsed.Hours}h {stopWatch?.Elapsed.Minutes}m {stopWatch?.Elapsed.Seconds}s {stopWatch?.Elapsed.Milliseconds}ms";
            solved = pos == 81;
            return solved;
        }

        private void ShowCell(int row, int col, Stopwatch? stopWatch, bool doUpdate = true)
        {
            dataGridView1[col, row].Value = grid[row, col] == 0 ? "" : grid[row, col].ToString();
            if (numbersToolStripMenuItem.Checked && doUpdate)
            {
                dataGridView1.Update();
            }

            if (stopWatch is not null && timeToolStripMenuItem.Checked && doUpdate)
            {
                label1.Text = $"Elapsed: {stopWatch?.Elapsed.Hours}h {stopWatch?.Elapsed.Minutes}m {stopWatch?.Elapsed.Seconds}s {stopWatch?.Elapsed.Milliseconds}ms";
                label1.Update();
            }
        }

        private async void StartButton_Click(object sender, EventArgs e)
        {
            if (solved)
                return;

            if (startButton.Text == "Start")
            {
                stopRequested = false;
                startButton.Text = "Stop";

                var ok = await Solve();

                startButton.Text = "Start";
                if (!ok && !stopRequested)
                    MessageBox.Show("No solution.");
            }
            else
            {
                stopRequested = true;
            }
        }

        private void ClearButton_Click(object sender, EventArgs e)
        {
            for (int x = 0; x < 9; x++)
            {
                for (int y = 0; y < 9; y++)
                {
                    grid[x, y] = 0;
                    StyleCell(x, y, false);
                    ShowCell(x, y, null, false);
                }
            }

            solved = false;
        }

        private void StyleCell(int r, int c, bool isClue)
        {
            boldFont ??= new Font(dataGridView1.Font, FontStyle.Bold);

            var style = dataGridView1[c, r].Style;
            style.Font = isClue ? boldFont : null;
            style.BackColor = isClue ? Color.Goldenrod
                : (r / 3 + c / 3) % 2 == 1 ? Color.Gainsboro
                : Color.White;
        }

        private void loadToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog { Filter = "Text files|*.txt|All files|*.*" };
            if (dlg.ShowDialog() != DialogResult.OK)
                return;

            var lines = File.ReadAllLines(dlg.FileName);

            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 9; c++)
                {
                    var ch = r < lines.Length && c < lines[r].Length ? lines[r][c] : '.';
                    dataGridView1[c, r].Value = ch is >= '1' and <= '9' ? ch.ToString() : null;
                    StyleCell(r, c, false);
                }
            }

            solved = false;
        }

        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!solved)
            {
                for (int r = 0; r < 9; r++)
                {
                    for (int c = 0; c < 9; c++)
                    {
                        var text = Convert.ToString(dataGridView1[c, r].Value);
                        grid[r, c] = int.TryParse(text, out var v)
                                     && v is >= 1 and <= 9 ? v : 0;

                        given[r, c] = grid[r, c] != 0;
                    }
                }
            }
            using var dlg = new SaveFileDialog { Filter = "Text files|*.txt|All files|*.*" };
            if (dlg.ShowDialog() != DialogResult.OK)
                return;

            var lines = new string[9];

            for (int r = 0; r < 9; r++)
            {
                var chars = new char[9];
                for (int c = 0; c < 9; c++)
                {
                    var text = Convert.ToString(dataGridView1[c, r].Value);
                    if (given[r, c])
                    {
                        chars[c] = int.TryParse(text, out var v) && v is >= 1 and <= 9 ? (char)('0' + v) : '.';
                    }
                    else
                    {
                        chars[c] = '.';
                    }
                }
                lines[r] = new string(chars);
            }

            File.WriteAllLines(dlg.FileName, lines);
        }
    }
}
