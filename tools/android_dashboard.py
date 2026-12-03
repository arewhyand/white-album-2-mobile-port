#!/usr/bin/env python3
# SPDX-License-Identifier: Apache-2.0
"""Local read-only dashboard for the Android port's persistent acceptance checklist."""
import argparse
from datetime import datetime
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
import json
import os
from pathlib import Path
import subprocess
from threading import Event, Thread
from contextlib import contextmanager

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'tools/android_dashboard'
WORK = ROOT.parent / 'Android QA'
ACTIVE = WORK / 'status.json'
RELEASE = {'apk-x86', 'apk-arm', 'launch', 'storage-tree', 'storage-recovery', 'engine', 'movie',
           'save-transfer', 'save-update', 'ios-shared', 'build-workflow', 'release-workflow', 'release-docs',
           'upgrade', 'clean-install', 'signing', 'source-audit', 'github-sync', 'release-publication'}
STATUSES = ('Not started', 'Investigating', 'Implementing', 'Implemented', 'Testing',
            'Failed verification', 'Locally accepted', 'Blocked', 'Deferred', 'Requires physical-device verification')
CRITICAL = {'launch', 'storage-recovery', 'save-slots', 'save-transfer', 'save-update', 'engine'}
MINOR = {'keyboard', 'evidence', 'release-docs'}
LOGS = {
    'baseline': ('Shared baseline', 'shared-baseline-imported.log'),
    'regression': ('Shared regression', 'shared-regression-final.log'),
    'reader-policy': ('Shared rendered reader choice and save policy', 'reader-policy-rendered.log'),
    'route-log': ('Original Android route choice and persisted flag', 'android-route-choice.log'),
    'managed': ('Managed Android publish', 'dotnet-android-probe.log'),
    'java': ('Android Java compile', 'gradle-java.log'),
    'native-x86': ('x86_64 native compile', 'wmv-x86_64.log'),
    'native-arm': ('ARM64 native compile', 'wmv-arm64-retry.log'),
    'export-x86': ('x86_64 APK export and verification', 'apk-x86_64-frame-ready.log'),
    'export-arm': ('ARM64 APK export and verification', 'apk-arm64-frame-ready.log'),
    'export-release': ('ARM64 release-mode export and verification', 'apk-arm64-release-mode.log'),
    'apk-verification': ('APK signatures, SDK levels and SHA-256 hashes', 'final-apk-verification.log'),
    'smoke': ('Final API 35 rendered-frame smoke', 'smoke-api35-final.log'),
    'api24-smoke': ('Final API 24 rendered-frame smoke', 'smoke-api24-final.log'),
    'video': ('Windows opening movie', 'shared-video.log'),
    'video-baseline': ('Unmodified public-source opening movie', 'desktop-unmodified-video.log'),
    'catalog': ('Windows companion catalog', 'shared-catalog.log'),
    'fixture': ('Emulator fixture upload', 'adb-fixture-push.log'),
    'main-import': ('Android Files archive staging', 'main-android-import.log'),
    'main-inventory': ('Main-game source and private-copy inventory', 'main-android-inventory.log'),
    'special-fixture': ('Companion fixture upload', 'special-android-fixture.log'),
    'special-import': ('Special Contents archive staging', 'special-android-import.log'),
    'special-inventory': ('Special Contents source and private-copy inventory', 'special-android-inventory.log'),
    'cutout-metrics': ('Reverse landscape cutout geometry', 'api35-cutout-metrics.log'),
    'save-roundtrip': ('Portable save byte-for-byte comparison', 'android-save-roundtrip.log'),
    'update-integrity': ('Same-signature APK replacement hashes', 'android-update-integrity.log'),
    'low-space-log': ('Low-space replacement integrity', 'low-space-replacement.log'),
    'interrupted-copy': ('Interrupted replacement and progress fixture restoration', 'interrupted-replacement.log'),
    'replay-log': ('Scene replay and restored test progress', 'scene-replay.log'),
    'lock-resume': ('Android sleep and wake verification', 'android-lock-resume.log'),
    'soak-log': ('Repeated production menu and media checks', 'android-soak.log'),
    'opening-audio': ('Decoded original opening audio and video tracks', 'original-opening-movie-check.log'),
    'audio-levels': ('Decoded Android gameplay audio levels', 'gameplay-audio-levels.log'),
    'companion-audio-levels': ('Decoded Android companion dialogue audio levels', 'companion-dialogue-audio-levels.log'),
    'drama-audio-levels': ('Decoded Android radio drama audio levels', 'special-drama-audio-levels.log'),
    'boot': ('API 35 ADB readiness', 'android-boot.log'),
    'claude-graphics': ('Claude Code graphics review', 'claude-graphics-review.txt'),
    'claude-storage': ('Claude Code import integrity review', 'claude-storage-review.txt'),
    'claude-save': ('Claude Code save and lifecycle review', 'claude-save-lifecycle-review.txt'),
    'update-managed': ('Updated Android managed compile', 'build61-managed.log'),
    'update-export-x86': ('Updated x86_64 APK export', 'build61-apk-x86.log'),
    'update-export-arm': ('Updated ARM64 APK export', 'build61-apk-arm.log'),
    'update-regression': ('Updated shared regression suite', 'build61-shared-regression.log'),
    'update-integrity-log': ('Version upgrade and data hashes', 'build61-upgrade.log'),
    'update-haptics-log': ('Android haptic waveform and Off toggle', 'build61-haptics-after.log'),
    'update-settings-log': ('Companion preference migration and recovery', 'build61-preferences-migration.log'),
    'update-lifecycle-log': ('Foreground and process recovery', 'build61-lifecycle.log'),
    'update-api24-log': ('Clean API 24 APK smoke', 'build61-api24-smoke.log'),
    'update-source-audit': ('Audited source paths and workflow scope', 'build61-source-audit.log'),
    'update-index-log': ('Packaged chapter-index verification', 'build61-chapter-index.log'),
    'update-claude': ('Independent Android update review', 'build61-claude-review.txt'),
}
OUTPUTS = {
    'apk-x86': ('x86_64 debug APK', 'WA2-Mobile-Emulator.apk'),
    'apk-arm': ('ARM64 debug APK', 'WA2-Mobile-Android-Debug.apk'),
    'apk-release-test': ('ARM64 release-mode APK, development certificate', 'WA2-Mobile-Android-Release-Mode-Test.apk'),
    'screen-launch': ('Final API 35 launch screenshot', 'API 35 smoke/final-cutout/launch.png'),
    'screen-resume': ('Final API 35 resume screenshot', 'API 35 smoke/final-cutout/resume.png'),
    'app-log': ('Final API 35 app log', 'API 35 smoke/final-cutout/app.log'),
    'screen-setup': ('API 35 offline Game Setup', 'API 35 smoke/offline/resume.png'),
    'api24-screen': ('Final API 24 resume screenshot', 'API 24 smoke/final/resume.png'),
    'folder-picker': ('Android Files folder picker', 'API 35 smoke/folder-picker.png'),
    'folder-rejected': ('Empty-folder import rejection', 'API 35 smoke/empty-folder.png'),
    'folder-consent': ('Android Files access confirmation', 'API 35 smoke/main-folder-consent.png'),
    'main-ready': ('Validated main game installation', 'API 35 smoke/main-import-complete.png'),
    'special-ready': ('Validated Special Contents installation', 'API 35 smoke/special-import-complete.png'),
    'special-consent': ('Special Contents folder access confirmation', 'API 35 smoke/special-folder-consent.png'),
    'special-catalog': ('Special Contents title and catalog', 'API 35 smoke/special-catalog.png'),
    'special-mini': ('Kazusa mini-after in the Android reader', 'API 35 smoke/special-mini-story.png'),
    'special-extra': ('Extra Episode in the Android reader', 'API 35 smoke/special-extra-story.png'),
    'special-quickload': ('Special Contents quick save restored', 'API 35 smoke/special-quickload-restored.png'),
    'special-pdf': ('Native PDF restored to the saved page', 'API 35 smoke/special-pdf-restored.png'),
    'special-novel': ('MAO scripted Digital Novel', 'API 35 smoke/special-scripted-novel.png'),
    'special-drama': ('Voice Drama with captions', 'API 35 smoke/special-drama-playing.png'),
    'special-drama-resume': ('Voice Drama restored at the paused position', 'API 35 smoke/special-drama-restored.png'),
    'special-drama-motion': ('Voice Drama recording with audio', 'API 35 smoke/special-drama.mp4'),
    'title-portrait': ('Original title screen', 'API 35 smoke/title-portrait.png'),
    'chapter-gates': ('Chapter selection on a fresh profile', 'API 35 smoke/initial-chapter-gates.png'),
    'unlocked-gates': ('Chapter selection with isolated completion flags', 'API 35 smoke/unlocked-chapter-gates.png'),
    'closing-chapter': ('Closing Chapter in the installed APK', 'API 35 smoke/closing-chapter.png'),
    'coda': ('Coda in the installed APK', 'API 35 smoke/coda.png'),
    'route-choice': ('Original Closing Chapter choice', 'API 35 smoke/route-choice.png'),
    'route-retained': ('Read choice marked after cold restart', 'API 35 smoke/route-retained.png'),
    'galleries': ('Main-game gallery navigation', 'API 35 smoke/galleries-menu.png'),
    'cg-gallery': ('CG gallery in portrait', 'API 35 smoke/cg-gallery.png'),
    'scene-gallery': ('Scene replay list', 'API 35 smoke/scene-replay.png'),
    'replay-return': ('Return to the unlocked scene gallery', 'API 35 smoke/scene-replay-return.png'),
    'music-gallery': ('Music Mode list', 'API 35 smoke/music-gallery.png'),
    'voice-gallery': ('Voice Message list', 'API 35 smoke/voice-gallery.png'),
    'portrait': ('Portrait gameplay', 'API 35 smoke/portrait-gameplay.png'),
    'landscape': ('Landscape gameplay', 'API 35 smoke/landscape-gameplay.png'),
    'compact-landscape': ('Compact gameplay in landscape', 'API 35 smoke/compact-landscape-gameplay.png'),
    'compact-portrait': ('Compact gameplay in portrait', 'API 35 smoke/compact-portrait-gameplay.png'),
    'tablet-landscape': ('Tablet gameplay in landscape', 'API 35 smoke/tablet-landscape-gameplay.png'),
    'tablet-portrait': ('Tablet gameplay in portrait', 'API 35 smoke/tablet-portrait-gameplay.png'),
    'reverse-landscape': ('Gameplay in reverse landscape', 'API 35 smoke/reverse-landscape-gameplay.png'),
    'reverse-cutout': ('Companion catalog with a static simulated cutout', 'API 35 smoke/final-cutout/resume.png'),
    'quick-load': ('Quick-load confirmation during rotation', 'API 35 smoke/quick-load-landscape-confirm.png'),
    'save-slots': ('Numbered save slots', 'API 35 smoke/save-slots-portrait.png'),
    'save-review': ('Imported save script fingerprint match', 'API 35 smoke/save-import-review.png'),
    'save-export': ('Native save export confirmation', 'API 35 smoke/save-export-complete.png'),
    'save-loaded': ('Baseline save loaded in Android', 'API 35 smoke/loaded-baseline-save.png'),
    'update-recovery': ('Reading point recovered after APK replacement', 'API 35 smoke/post-update-recovery.png'),
    'mao-active': ('MAO profile active during gameplay', 'API 35 smoke/mao-active.png'),
    'mao-gameplay': ('MAO English dialogue', 'API 35 smoke/mao-gameplay.png'),
    'todokanai-return': ('Reading point after switching back to Todokanai', 'API 35 smoke/translation-returned.png'),
    'patch-import': ('Verified MAO patch imported through Android Files', 'API 35 smoke/translation-native-import.png'),
    'patch-rejected': ('Unsupported translation document rejected', 'API 35 smoke/translation-rejected.png'),
    'files-keyboard': ('Android Files search keyboard', 'API 35 smoke/android-files-keyboard.png'),
    'reading-swipe': ('Configured swipe opens history', 'API 35 smoke/gesture-history.png'),
    'auto-reader': ('Auto mode advanced the passage', 'API 35 smoke/auto-reader.png'),
    'skip-reader': ('Already-read skip in the reader', 'API 35 smoke/skip-reader.png'),
    'power-saver': ('Android battery saver applied to the mobile settings', 'API 35 smoke/battery-saver.png'),
    'lock-screen-return': ('Reading point after screen lock and wake', 'API 35 smoke/lock-resume.png'),
    'soak-last-play': ('Voice Drama playing on the sixth cycle', 'API 35 smoke/soak-drama-6.png'),
    'soak-last-catalog': ('Catalog after the sixth playback cycle', 'API 35 smoke/soak-catalog.png'),
    'low-space': ('Main-game replacement rejected under low storage', 'API 35 smoke/low-space-replacement.png'),
    'retry-recovery': ('Special Contents reopened after interrupted replacement', 'API 35 smoke/companion-after-interruption.png'),
    'history-voice': ('Voice replay from companion history', 'API 35 smoke/history-voice-replay.png'),
    'motion': ('Android production recording', 'API 35 smoke/gameplay.mp4'),
    'launch-motion': ('Android setup and title navigation recording', 'API 35 smoke/launch-and-opening.mp4'),
    'opening-motion': ('Original opening and skip recording with audio', 'API 35 smoke/original-opening-movie.mp4'),
    'opening-lyrics': ('Original opening with bilingual lyrics', 'API 35 smoke/movie-before-skip.png'),
    'opening-return': ('Title after skipping the original opening', 'API 35 smoke/movie-skip-title.png'),
    'update-inventory': ('Shared and Android update inventory', 'Build61-change-inventory.md'),
    'update-apk-x86': ('Build 61 x86_64 emulator APK', 'WA2-Mobile-0.4.0-build61-Emulator.apk'),
    'update-apk-arm': ('Build 61 ARM64 local QA APK', 'WA2-Mobile-0.4.0-build61-Android-QA.apk'),
    'update-layout-portrait': ('Updated portrait layout editor', 'layout-editor-portrait.png'),
    'update-layout-landscape': ('Updated landscape layout editor', 'layout-editor-landscape.png'),
    'update-title-editor': ('Title-screen layout preview', 'build61-title-layout-editor.png'),
    'update-compact': ('Compact device reader', 'build61-compact.png'),
    'update-large': ('Large device reader', 'build61-large.png'),
    'update-api24': ('Clean API 24 Game Setup', 'API 24 Build 61/resume.png'),
    'update-opening': ('Leaf opening in portrait', 'build61-leaf-9.0.png'),
    'update-choice': ('Closing Chapter choice transition', 'build61-choice-transition.mp4'),
    'update-mao': ('MAO passage after translation change', 'build61-mao-passage.png'),
    'update-todokanai': ('Todokanai passage restored', 'build61-todokanai-return.png'),
    'update-special': ('Special Contents mini-after in the reader', 'build61-special-reader.png'),
    'update-drama': ('Voice Drama with stereo sound', 'build61-special-voice-drama-aac.mp4'),
    'update-progress-slot': ('Chapter estimate in a save slot', 'build61-quicksave-progress.png'),
}


def now():
    return datetime.now().astimezone().isoformat(timespec='seconds')


@contextmanager
def locked():
    WORK.mkdir(parents=True, exist_ok=True)
    with (WORK / 'status.lock').open('a+b') as handle:
        if os.name == 'nt':
            import msvcrt
            handle.seek(0)
            msvcrt.locking(handle.fileno(), msvcrt.LK_LOCK, 1)
        else:
            import fcntl
            fcntl.flock(handle.fileno(), fcntl.LOCK_EX)
        yield


def save(data):
    ACTIVE.parent.mkdir(parents=True, exist_ok=True)
    pending = ACTIVE.with_suffix('.pending')
    pending.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    pending.replace(ACTIVE)


def load():
    return json.loads(ACTIVE.read_text(encoding='utf-8'))


def initialize(logs, checklist):
    if ACTIVE.is_file():
        data = load()
        if logs is not None:
            data['logs'] = str(logs.resolve())
            save(data)
        return
    tasks = {}
    for row in checklist.read_text(encoding='utf-8').splitlines():
        if not row or row.startswith('#'):
            continue
        key, category, title, iw, vw, deps, acceptance, impl = (item.strip() for item in row.split('|'))
        tasks[key] = {'category': category, 'title': title, 'iw': int(iw), 'vw': int(vw),
                      'dependencies': deps.split(',') if deps else [], 'acceptance': acceptance,
                      'implemented': impl == '1', 'status': 'Requires physical-device verification' if iw == '0'
                      else 'Implemented' if impl == '1' else 'Not started', 'updated': now(), 'note': '', 'evidence': []}
    data = {'logs': str(logs.resolve()) if logs else None, 'tasks': tasks, 'events': [], 'history': [],
            'activity': {'milestone': 'Local verification', 'task': 'Android acceptance checklist',
                         'operation': 'Awaiting evidence', 'detail': 'The checklist is ready for implementation and verification results.',
                         'next': 'Record the source review and export status.', 'blocker': '', 'at': now(), 'since': now()},
            'emulators': [
                {'profile': 'Pixel 6 / WA2_API35', 'api': 35, 'screen': '1080 × 2400, 420 dpi', 'orientation': 'Portrait and landscape planned',
                 'cutout': 'Pixel 6 default', 'navigation': 'Default gesture mode', 'abi': 'x86_64', 'task': 'emu-35'},
                {'profile': 'Minimum API AVD', 'api': 24, 'screen': 'Pending configuration', 'orientation': 'Pending',
                 'cutout': 'Pending', 'navigation': 'Pending', 'abi': 'x86_64', 'task': 'emu-24'},
            ]}
    event(data, 'Dashboard started', f'Loaded acceptance requirements from {checklist.name}.')
    save(data)


def event(data, title, detail, evidence=()):
    data['events'].append({'at': now(), 'title': title, 'detail': detail, 'evidence': list(evidence)})


def update(data, key, status, note='', evidence=()):
    task = data['tasks'][key]
    if status == task['status'] and note == task['note'] and list(evidence) == task['evidence']:
        return False
    previous = task['status']
    task.update(status=status, note=note, evidence=list(evidence), updated=now())
    if status in ('Implemented', 'Testing', 'Failed verification', 'Locally accepted') and task['iw']:
        task['implemented'] = True
    event(data, task['title'], f'{status}. {note}'.strip(), evidence)
    if status == 'Failed verification' and status != previous:
        data['events'][-1]['defect'] = 'Opened'
    elif previous == 'Failed verification' and status == 'Locally accepted':
        data['events'][-1]['defect'] = 'Resolved'
    return True


def weights(data):
    local = [task for task in data['tasks'].values() if task['iw']]
    physical = [task for task in data['tasks'].values() if not task['iw']]
    release = [task for key, task in data['tasks'].items() if key in RELEASE]
    iw = sum(task['iw'] for task in local)
    vw = sum(task['vw'] for task in local)
    implemented = sum(task['iw'] for task in local if task['implemented'])
    accepted = sum(task['vw'] for task in local if task['status'] == 'Locally accepted')
    def verification(items):
        total = sum(task['vw'] for task in items)
        return 100 * sum(task['vw'] for task in items if task['status'] == 'Locally accepted') / total if total else 0
    return {'overall': 100 * (accepted + implemented) / (iw + vw), 'implementation': 100 * implemented / iw,
            'verification': 100 * accepted / vw, 'release': verification(release), 'physical': verification(physical),
            'remaining': iw + vw - implemented - accepted}


def evidence_files(data):
    paths = {key: (label, WORK / file) for key, (label, file) in OUTPUTS.items()}
    paths.update({'parity': ('Repository parity matrix', ROOT / 'docs/ANDROID_PARITY.md'),
                  'guide': ('Build and installation guide', ROOT / 'ANDROID_PORT.md')})
    if data['logs']:
        paths.update({key: (label, Path(data['logs']) / file) for key, (label, file) in LOGS.items()})
    return {key: (label, path) for key, (label, path) in paths.items() if path.is_file()}


def automatic(data):
    files = evidence_files(data)
    def contains(key, phrase):
        if key not in files:
            return False
        with files[key][1].open('rb') as source:
            source.seek(max(0, files[key][1].stat().st_size - 80_000))
            return phrase.encode('utf-8') in source.read()
    checks = (
        ('sdk', 'managed', 'net-probe', 'Pinned .NET SDK published for android-x64; the Gradle Java compile passed.'),
        ('codec-x86', 'native-x86', 'WMV plugin build completed', 'FFmpeg and the x86_64 Godot extension compiled.'),
        ('codec-arm', 'native-arm', 'WMV plugin build completed', 'FFmpeg and both ARM64 extension configurations compiled.'),
        ('ios-baseline', 'baseline', 'Local checks passed', 'Managed, Python and Windows production-render baseline passed.'),
        ('ios-shared', 'regression', 'Local checks passed', 'Shared suite passed on Windows; no iOS IPA was rebuilt.'),
        ('desktop-special', 'catalog', 'WA2_CATALOG_SELECTION passed', 'A companion story opened from the Windows production catalog.'),
        ('desktop-video', 'video', 'WA2_VIDEO_SMOKE passed', 'The Windows production player decoded the opening.'),
        ('emu-35', 'boot', 'BOOT_COMPLETED API 35 x86_64', 'ADB confirmed boot completion on the dedicated API 35 AVD.'),
        ('launch', 'smoke', 'Visible launch, screenshot capture, and foreground recovery passed', 'The installed APK drew a visible interface and resumed in the same process.'),
    )
    changed = False
    for key, evidence, phrase, note in checks:
        if (key in data['tasks'] and data['tasks'][key]['status'] != 'Locally accepted' and contains(evidence, phrase)
                and (key != 'sdk' or contains('java', 'BUILD SUCCESSFUL'))):
            changed |= update(data, key, 'Locally accepted', note, (evidence,))
    if 'desktop-video' in data['tasks'] and not contains('video', 'WA2_VIDEO_SMOKE passed') and contains('video', 'did not advance by 30'):
        checked_baseline = contains('video-baseline', 'did not advance by 30')
        detail = ('The twenty-second Windows movie probe timed out on both the unmodified public commit and the Android branch.' if checked_baseline
                  else 'The separate real-resource Windows movie probe exceeded its twenty-second deadline.')
        changed |= update(data, 'desktop-video', 'Failed verification', detail, ('video', 'video-baseline') if checked_baseline else ('video',))
    if 'launch' in data['tasks'] and contains('smoke', 'RuntimeError:') and not contains('smoke', 'Visible launch'):
        changed |= update(data, 'launch', 'Failed verification', 'The installed APK did not pass the visible launch and resume check.', ('smoke',))
    for key, log in (('apk-x86', 'export-x86'), ('apk-arm', 'export-arm')):
        if key in data['tasks'] and data['tasks'][key]['status'] != 'Locally accepted' and key in files and contains(log, OUTPUTS[key][1]):
            changed |= update(data, key, 'Locally accepted', 'APK passed packaging checks and has a local output file.', (key, log))
    return changed


def record_weights(data):
    progress = weights(data)
    if not data['history'] or any(data['history'][-1].get(key) != value for key, value in progress.items()):
        data['history'].append({'at': now(), **progress})


def serve(port):
    stop = Event()
    def poll():
        while not stop.is_set():
            try:
                with locked():
                    data = load()
                    if automatic(data) or not data['history']:
                        record_weights(data)
                        save(data)
            except (OSError, ValueError):
                pass
            stop.wait(5)

    class Handler(SimpleHTTPRequestHandler):
        def do_GET(self):
            if self.path == '/api/status':
                data = load()
                assets = evidence_files(data)
                data['artifacts'] = [{'id': key, 'title': label, 'filename': path.name,
                                      'updated': datetime.fromtimestamp(path.stat().st_mtime).astimezone().isoformat(timespec='seconds')}
                                     for key, (label, path) in assets.items()]
                git = subprocess.run(['git', 'branch', '--show-current'], cwd=ROOT, capture_output=True, text=True, timeout=5)
                rev = subprocess.run(['git', 'rev-parse', '--short', 'HEAD'], cwd=ROOT, capture_output=True, text=True, timeout=5)
                data['git'] = {'branch': git.stdout.strip(), 'revision': rev.stdout.strip()}
                for key, task in data['tasks'].items():
                    task['priority'] = 'Physical' if not task['iw'] else 'P0' if key in CRITICAL else 'P2' if key in MINOR else 'P1'
                data['progress'] = weights(data)
                data['delegates'] = list(data.get('delegates', {}).values())
                data['release_tasks'] = sorted(RELEASE.intersection(data['tasks']))
                data.pop('logs', None)
                body = json.dumps(data, ensure_ascii=False).encode('utf-8')
                self.send_response(200)
                self.send_header('Content-Type', 'application/json; charset=utf-8')
                self.send_header('Cache-Control', 'no-store')
                self.send_header('Content-Length', str(len(body)))
                self.end_headers()
                self.wfile.write(body)
            else:
                super().do_GET()

        def translate_path(self, route):
            if route in ('/', '/index.html'):
                return str(ASSETS / 'index.html')
            if route.startswith('/evidence/'):
                entry = evidence_files(load()).get(route.removeprefix('/evidence/'))
                if entry:
                    return str(entry[1])
            return str(ASSETS / 'missing')

        def log_message(self, *_):
            pass

    with ThreadingHTTPServer(('127.0.0.1', port), Handler) as server:
        (WORK / 'dashboard.pid').write_text(str(os.getpid()), encoding='ascii')
        Thread(target=poll, daemon=True).start()
        print(f'http://127.0.0.1:{port}/', flush=True)
        try:
            server.serve_forever()
        finally:
            stop.set()


def main():
    global WORK, ACTIVE
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--workspace', type=Path, default=WORK, help='Directory for this checklist and its local evidence')
    parser.add_argument('--checklist', type=Path, default=ROOT / 'tools/android_dashboard_tasks.txt',
                        help='Seed checklist used when the workspace has no status file')
    parser.add_argument('--logs', type=Path, help='Optional local tool log directory, retained in status.json')
    commands = parser.add_subparsers(dest='command', required=True)
    server = commands.add_parser('serve')
    server.add_argument('--port', type=int, default=8768)
    task = commands.add_parser('task')
    task.add_argument('id')
    task.add_argument('status', choices=STATUSES)
    task.add_argument('--note', default='')
    task.add_argument('--evidence', nargs='*', default=[])
    activity = commands.add_parser('activity')
    for field in ('milestone', 'task', 'operation', 'detail', 'next'):
        activity.add_argument('--' + field, required=True)
    activity.add_argument('--blocker', default='')
    scope = commands.add_parser('scope', help='Add a newly discovered acceptance requirement')
    scope.add_argument('id')
    scope.add_argument('--category', required=True)
    scope.add_argument('--title', required=True)
    scope.add_argument('--implementation-weight', type=int, required=True)
    scope.add_argument('--verification-weight', type=int, required=True)
    scope.add_argument('--acceptance', required=True)
    scope.add_argument('--reason', required=True)
    delegate = commands.add_parser('delegate', help='Record a bounded delegated investigation')
    delegate.add_argument('id')
    delegate.add_argument('--agent', default='Claude Code')
    delegate.add_argument('--task', required=True)
    delegate.add_argument('--status', choices=('Running', 'Awaiting review', 'Reviewed', 'Verified', 'Unavailable'), required=True)
    delegate.add_argument('--note', default='')
    delegate.add_argument('--evidence', nargs='*', default=[])
    args = parser.parse_args()
    WORK = args.workspace.resolve()
    ACTIVE = WORK / 'status.json'
    with locked():
        initialize(args.logs, args.checklist.resolve())
    if args.command == 'serve':
        serve(args.port)
        return
    with locked():
        data = load()
        if args.command == 'task':
            update(data, args.id, args.status, args.note, args.evidence)
        elif args.command == 'delegate':
            data.setdefault('delegates', {})[args.id] = {'agent': args.agent, 'task': args.task, 'status': args.status,
                'note': args.note, 'evidence': args.evidence, 'at': now()}
            event(data, f'{args.agent} · {args.task}', f'{args.status}. {args.note}'.strip(), args.evidence)
        elif args.command == 'scope':
            if args.id in data['tasks'] or args.implementation_weight < 1 or args.verification_weight < 1:
                parser.error('New checklist items require a unique ID and positive weights.')
            data['tasks'][args.id] = {'category': args.category, 'title': args.title, 'iw': args.implementation_weight,
                                      'vw': args.verification_weight, 'dependencies': [], 'acceptance': args.acceptance,
                                      'implemented': False, 'status': 'Not started', 'updated': now(),
                                      'note': args.reason, 'evidence': []}
            event(data, 'Scope adjustment', f'{args.title}. {args.reason}')
        else:
            fields = {key: getattr(args, key) for key in ('milestone', 'task', 'operation', 'detail', 'next', 'blocker')}
            since = data['activity']['since'] if fields['task'] == data['activity']['task'] else now()
            data['activity'] = {**fields, 'at': now(), 'since': since}
            event(data, fields['task'], fields['detail'])
        record_weights(data)
        save(data)


if __name__ == '__main__':
    main()
