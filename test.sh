#!/bin/sh
# Builds once, then runs the slow and the quick tests side by side. A test that hangs is stopped after 40 seconds.
cd "$(dirname "$0")" || exit 1
dotnet build PetSimulator.Tests -v q --nologo || exit 1
run() { dotnet test PetSimulator.Tests --no-build --nologo --blame-hang-timeout 40s --results-directory "PetSimulator.Tests/bin/results-$1" --filter "$2"; }
run slow "FullyQualifiedName~SamplePrograms|FullyQualifiedName~PetSpeedIsClose|FullyQualifiedName~StopKeyBreaksLoop" & slow=$!
run window "FullyQualifiedName~WindowTests" & window=$!
run quick "FullyQualifiedName!~SamplePrograms&FullyQualifiedName!~PetSpeedIsClose&FullyQualifiedName!~StopKeyBreaksLoop&FullyQualifiedName!~WindowTests"; quick=$?
wait $slow; slow=$?
wait $window; window=$?
[ $quick -eq 0 ] && [ $slow -eq 0 ] && [ $window -eq 0 ]
