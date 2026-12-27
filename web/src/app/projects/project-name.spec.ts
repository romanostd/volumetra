import { projectNameOf } from './project-name';

describe('projectNameOf', () => {
  it('joins the file names without the extension', () => {
    expect(projectNameOf(['arquitetura.ifc', 'estrutura.IFC'])).toBe('arquitetura + estrutura');
  });

  it('fits in the length the API accepts', () => {
    const name = projectNameOf(['a'.repeat(80), 'b'.repeat(80)]);

    expect(name).toHaveLength(100);
    expect(name.endsWith('…')).toBe(true);
  });
});
