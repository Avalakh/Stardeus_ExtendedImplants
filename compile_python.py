import subprocess
import os
import sys

# Change to the script directory
script_dir = os.path.dirname(os.path.abspath(__file__))
os.chdir(script_dir)

# Run build.bat
try:
    result = subprocess.run(['build.bat'], shell=True, check=True, capture_output=False)
    sys.exit(result.returncode)
except subprocess.CalledProcessError as e:
    print(f"Compilation failed with exit code {e.returncode}")
    sys.exit(e.returncode)
except Exception as e:
    print(f"Error: {e}")
    sys.exit(1)
