"""重新 subset 中文圓體：抽晒 TongLau 用得到嘅字（全部 .cs + docs/spec.md），
生成 Assets/Resources/Fonts/cjk_round.ttf。改咗 UI 中文字串之後一定要重跑。
"""
import glob
import os
import re
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC_URL = 'https://github.com/justfont/open-huninn-font/releases/download/v2.0/jf-openhuninn-2.0.ttf'
FULL_TTF = '/tmp/jf-openhuninn.ttf'
OUT_TTF = os.path.join(ROOT, 'Assets/Resources/Fonts/cjk_round.ttf')


def main():
    if not os.path.exists(FULL_TTF):
        print('下載 jf open 粉圓…')
        urllib.request.urlretrieve(SRC_URL, FULL_TTF)

    chars = set()
    for path in glob.glob(os.path.join(ROOT, 'Assets/Scripts/**/*.cs'), recursive=True):
        src = open(path, encoding='utf-8').read()
        for s in re.findall(r'"([^"]*[\u4e00-\u9fff][^"]*)"', src):
            chars |= set(s)
    for jf in glob.glob(os.path.join(ROOT, 'Assets/Resources/**/*.json'), recursive=True):
        txt = open(jf, encoding='utf-8').read()
        chars |= set(c for c in txt if '\u4e00' <= c <= '\u9fff')
    for doc in glob.glob(os.path.join(ROOT, 'docs/*.md')):
        txt = open(doc, encoding='utf-8').read()
        chars |= set(c for c in txt if '\u4e00' <= c <= '\u9fff')
    chars |= set(chr(c) for c in range(32, 127))
    chars |= set('（）！？…，。：、＋－「」·')

    text_file = '/tmp/tl_chars.txt'
    open(text_file, 'w', encoding='utf-8').write(''.join(sorted(chars)))

    from fontTools import subset
    subset.main([
        FULL_TTF,
        f'--text-file={text_file}',
        f'--output-file={OUT_TTF}',
        '--layout-features=*',
        '--no-hinting',
        '--desubroutinize',
        '--drop-tables+=DSIG',
    ])
    print('字數', len(chars), '輸出', OUT_TTF, os.path.getsize(OUT_TTF), 'bytes')


if __name__ == '__main__':
    main()
