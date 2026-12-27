const REQUIRED_BY_TOOLS = /@license|@preserve/;
const HTML_COMMENT = /<!--[\s\S]*?-->/g;

export default {
  meta: {
    type: 'suggestion',
    fixable: 'code',
    schema: [],
    messages: { comment: 'Explain it with a name, a test or an ADR instead of a comment.' },
  },
  create(context) {
    const { sourceCode } = context;
    return {
      'Program, StyleSheet'() {
        for (const [start, end] of commentRanges(sourceCode)) {
          context.report({
            loc: {
              start: sourceCode.getLocFromIndex(start),
              end: sourceCode.getLocFromIndex(end),
            },
            messageId: 'comment',
            fix: (fixer) => fixer.removeRange(withItsLine(sourceCode.text, start, end)),
          });
        }
      },
    };
  },
};

function commentRanges(sourceCode) {
  if (sourceCode.parserServices?.convertNodeSourceSpanToLoc) {
    return [...sourceCode.text.matchAll(HTML_COMMENT)].map(({ 0: text, index }) => [
      index,
      index + text.length,
    ]);
  }
  const comments = sourceCode.getAllComments?.() ?? sourceCode.comments;
  return comments
    .filter(({ value }) => !REQUIRED_BY_TOOLS.test(value))
    .map((comment) => sourceCode.getRange(comment));
}

function withItsLine(text, start, end) {
  const lineStart = text.lastIndexOf('\n', start - 1) + 1;
  const isAloneInLine = !text.slice(lineStart, start).trim() && text[end] === '\n';
  return isAloneInLine ? [lineStart, end + 1] : [start, end];
}
