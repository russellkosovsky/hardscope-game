"""Shared helpers for the asset fetchers. Downloads use curl (urllib hangs on IPv6 on this network)."""
import json, os, subprocess, sys, fcntl
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from where import RAW, WORK, BLENDER
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
CREDITS = os.path.join(ROOT, 'Tools', 'assets', 'credits.json')
UA = 'asset-fetch/1.0'

def curl(url, out, timeout=600):
    os.makedirs(os.path.dirname(out), exist_ok=True)
    if os.path.exists(out) and os.path.getsize(out) > 0:
        return True
    tmp = out + '.part'
    r = subprocess.run(['curl', '-sfL', '--retry', '3', '--connect-timeout', '15', '-m', str(timeout), '-A', UA, '-o', tmp, url])
    if r.returncode == 0 and os.path.exists(tmp) and os.path.getsize(tmp) > 0:
        os.replace(tmp, out); return True
    if os.path.exists(tmp): os.remove(tmp)
    print('FAILED', url); return False

def curl_json(url, timeout=60):
    r = subprocess.run(['curl', '-sfL', '--retry', '3', '--connect-timeout', '15', '-m', str(timeout), '-A', UA, url], capture_output=True)
    return json.loads(r.stdout) if r.returncode == 0 and r.stdout else None

def credit(key, **info):
    """Record who made an asset and under what licence. Every third-party asset in the game must have one."""
    with open(CREDITS + '.lock', 'w') as lk:
        fcntl.flock(lk, fcntl.LOCK_EX)
        d = json.load(open(CREDITS)) if os.path.exists(CREDITS) else {}
        d[key] = {**d.get(key, {}), **info}
        json.dump(d, open(CREDITS, 'w'), indent=1, sort_keys=True, ensure_ascii=False)
