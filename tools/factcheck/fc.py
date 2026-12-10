"""Launcher: `python tools/factcheck/fc.py <command> ...` (same as `python -m factcheck`)."""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

from factcheck.cli import main  # noqa: E402

sys.exit(main())
