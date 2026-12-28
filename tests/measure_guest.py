"""Summarize VM framebuffer changes from Measure-Guest.ps1, with no image data."""
import sys
from pathlib import Path

def timing(samples, index):
    timestamps = [samples[0][0]]
    for a, b in zip(samples, samples[1:]):
        if b[index] != a[index]:
            timestamps.append(b[0])
    gaps = [b-a for a, b in zip(timestamps, timestamps[1:])]
    gaps.append(samples[-1][0] - timestamps[-1])
    rate = (len(timestamps)-1)*1000 / (samples[-1][0]-samples[0][0])
    return rate, sorted(gaps)[int(len(gaps)*.95)], max(gaps)

def measure(path):
    data = [list(map(int, row.split())) for row in path.read_text().splitlines()]
    failures = 0
    print(path.name)
    print("activity  samples/s  reference/s  changes/s  p95_ms  max_ms")
    for i, name in enumerate(("Snack", "Read", "Butterfly", "Groom", "Nap"), 1):
        block = [row for row in data if row[1] == 0xd60077 + i*8192]
        if len(block)<2 or block[-1][0]-block[0][0] < 4500:
            raise ValueError(f"{name} missing or too short. Check guest DPI and window positions.")
        fps, p95, longest = timing(block, 3)
        samples = timing(block, 0)[0]
        print(f"{name:10}  {samples:6.1f}     {timing(block, 2)[0]:6.1f}     {fps:6.1f}   {p95:5}   {longest:5}")
        failures += fps < 19 or longest > 200 or samples < 40
    print("failures", failures)
    return failures

if __name__ == "__main__":
    sys.exit(measure(Path(sys.argv[1])))
