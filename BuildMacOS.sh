#!/bin/bash

echo "========================================"
echo "  Mars Base - macOS Build Script"
echo "========================================"
echo ""

UNITY_PATH="/Applications/Unity/Hub/Editor/2022.3.20f1/Unity.app/Contents/MacOS/Unity"
PROJECT_PATH="$( cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd )"
BUILD_PATH="$PROJECT_PATH/Build/macOS/"
BUILD_NAME="MarsBase.app"

echo "Project Path: $PROJECT_PATH"
echo "Build Path: $BUILD_PATH"
echo ""

mkdir -p "$BUILD_PATH"

echo "Building macOS version..."
"$UNITY_PATH" -batchmode -quit -projectPath "$PROJECT_PATH" -buildOSXUniversalPlayer "$BUILD_PATH$BUILD_NAME" -logFile build.log

if [ $? -eq 0 ]; then
    echo ""
    echo "========================================"
    echo "  Build Successful!"
    echo "  Output: $BUILD_PATH$BUILD_NAME"
    echo "========================================"
else
    echo ""
    echo "========================================"
    echo "  Build Failed!"
    echo "  Check build.log for details."
    echo "========================================"
fi

echo ""
