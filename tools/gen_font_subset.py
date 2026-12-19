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
SERIF_URL = 'https://github.com/notofonts/noto-cjk/raw/main/Serif/OTF/TraditionalChinese/NotoSerifCJKtc-Bold.otf'
SERIF_SRC = '/tmp/NotoSerifTC-Bold.otf'
SERIF_OUT = os.path.join(ROOT, 'Assets/Resources/Fonts/serif_bold.otf')
KAI_URL = 'https://github.com/lxgw/LxgwWenkaiTC/releases/download/v1.530/LXGWWenKaiTC-Medium.ttf'
KAI_SRC = '/tmp/LXGWWenKaiTC-Medium.ttf'
KAI_OUT = os.path.join(ROOT, 'Assets/Resources/Fonts/kai.ttf')


def main():
    if not os.path.exists(FULL_TTF):
        print('下載 jf open 粉圓…')
        urllib.request.urlretrieve(SRC_URL, FULL_TTF)

    chars = set()
    for path in glob.glob(os.path.join(ROOT, 'Assets/**/*.cs'), recursive=True):
        src = open(path, encoding='utf-8').read()
        # 逐行拎字串：成個檔一次過搵會俾引號／註解打亂配對，漏字（例如「離」）
        for line in src.splitlines():
            for s in re.findall(r'"([^"]*[\u4e00-\u9fff][^"]*)"', line):
                chars |= set(s)
    for jf in glob.glob(os.path.join(ROOT, 'Assets/Resources/**/*.json'), recursive=True):
        txt = open(jf, encoding='utf-8').read()
        chars |= set(c for c in txt if '\u4e00' <= c <= '\u9fff')
    for doc in glob.glob(os.path.join(ROOT, 'docs/*.md')):
        txt = open(doc, encoding='utf-8').read()
        chars |= set(c for c in txt if '\u4e00' <= c <= '\u9fff')
    chars |= set(chr(c) for c in range(32, 127))
    chars |= {'\u00a0'}
    chars |= set('（）！？…，。：、＋－「」·✕')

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

    # 標題用明體（Noto Serif TC Bold，OFL）
    if not os.path.exists(SERIF_SRC):
        print('下載 Noto Serif TC Bold…')
        urllib.request.urlretrieve(SERIF_URL, SERIF_SRC)
    subset.main([
        SERIF_SRC,
        f'--text-file={text_file}',
        f'--output-file={SERIF_OUT}',
        '--no-hinting',
        '--desubroutinize',
        '--drop-tables+=DSIG',
    ])
    print('明體輸出', SERIF_OUT, os.path.getsize(SERIF_OUT), 'bytes')

    # 手寫楷體（LXGW WenKai TC Medium，OFL）—— 守則紙用
    if not os.path.exists(KAI_SRC):
        print('下載 LXGW WenKai TC…')
        urllib.request.urlretrieve(KAI_URL, KAI_SRC)
    subset.main([
        KAI_SRC,
        f'--text-file={text_file}',
        f'--output-file={KAI_OUT}',
        '--no-hinting',
        '--desubroutinize',
        '--drop-tables+=DSIG',
    ])
    print('楷體輸出', KAI_OUT, os.path.getsize(KAI_OUT), 'bytes')


if __name__ == '__main__':
    main()
