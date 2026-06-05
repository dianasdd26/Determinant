using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Determinant
{
    public class DeterminantResult
    {
        public long Id { get; set; }
        public int MatrixSize { get; set; }
        public double DeterminantValue { get; set; }
        public string MatrixData { get; set; } = string.Empty;
        public DateTime CalculationDate { get; set; }
        public long CalculationTimeMs { get; set; }
    }
}
