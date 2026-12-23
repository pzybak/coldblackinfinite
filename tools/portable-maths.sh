#!/bin/sh
# Swaps .NET's platform maths (Math.Sin, Math.Pow, ...: each OS's C library, which rounds the last bit its own way) for the portable sim/DMath.cs
# in the simulation, the network code, the server, and the client files that build geometry from seeds. Safe to run again: it only touches what is left.
# Run it after merging a branch that added new calls; the test "portable maths: ..." lists any it finds.
cd "$(dirname "$0")/.." || exit 1
FILES=$(grep -rlE '\bMath\.(Sin|Cos|Tan|Asin|Acos|Atan2?|Exp|Log10|Log|Pow|Cbrt|Tanh)\(' sim net server --include='*.cs' | grep -v '/obj/\|/bin/')
FILES="$FILES client/src/GroundView.cs client/src/FieldView.cs client/src/RockView.cs client/src/CrashSite.cs"
perl -pi -e 's/(?<![\w.])Math\.(Sin|Cos|Tan|Asin|Acos|Atan2|Atan|Exp|Log10|Log|Pow|Cbrt|Tanh)\(/DMath.$1(/g' $FILES
grep -rnP '(?<![\w.])Math\.(Sin|Cos|Tan|Asin|Acos|Atan2?|Exp|Log10|Log|Pow|Cbrt|Tanh)\(' sim net server --include='*.cs' && echo "left over: see above" || echo "no platform maths left in sim, net and server"
