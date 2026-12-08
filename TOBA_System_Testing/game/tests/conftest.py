"""Select revised remaining cases, while preserving previously patched tests."""
import re
from editor_control import is_editor

def pytest_collection_modifyitems(config, items):
    replaced={'67','68','70','71'}
    if is_editor():
        replaced.update({'69','73'})
    removed=[]
    kept=[]
    for item in items:
        match=re.search(r'test_ST_(\d+)_',item.name)
        if (item.path.name=='test_more.py' and match and match.group(1) in replaced) or (not is_editor() and item.path.name=='test_remaining.py' and match and match.group(1) in {'69','73'}):
            removed.append(item)
        else:
            kept.append(item)
    items[:]=kept
    if removed:
        config.hook.pytest_deselected(items=removed)
